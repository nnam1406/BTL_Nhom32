namespace PianoTiles.Core.Entities;

/// <summary>Hợp âm ba (trưởng/thứ). Cao độ tính bằng semitone so với nốt C (0 = C4).</summary>
/// <param name="Name">Tên hiển thị (C, Dm, F#, Bb, Am...).</param>
/// <param name="Root">Nốt chủ, 0..11.</param>
/// <param name="Minor">true = hợp âm thứ.</param>
public readonly record struct Chord(string Name, int Root, bool Minor)
{
    private static readonly int[] NaturalRoots = { 9, 11, 0, 2, 4, 5, 7 }; // A B C D E F G

    /// <summary>Nốt quãng ba.</summary>
    public int Third => Root + (Minor ? 3 : 4);

    /// <summary>Nốt quãng năm.</summary>
    public int Fifth => Root + 7;

    /// <summary>Cao độ <paramref name="semitone"/> (mọi quãng tám) có thuộc hợp âm không.</summary>
    public bool Contains(int semitone)
    {
        int pitchClass = Mod12(semitone);
        return pitchClass == Mod12(Root) || pitchClass == Mod12(Third) || pitchClass == Mod12(Fifth);
    }

    /// <summary>
    /// Đọc tên hợp âm kiểu lead sheet: chữ cái A–G, tuỳ chọn dấu thăng <c>#</c> / giáng <c>b</c>, tuỳ chọn <c>m</c> (thứ).
    /// Ví dụ: <c>C</c>, <c>Am</c>, <c>F#m</c>, <c>Bb</c>.
    /// </summary>
    /// <exception cref="ArgumentException">Tên không hợp lệ.</exception>
    public static Chord Parse(string name)
    {
        if (!TryParse(name, out Chord chord))
        {
            throw new ArgumentException($"Chord name '{name}' is invalid (expected e.g. C, Am, F#m, Bb).", nameof(name));
        }

        return chord;
    }

    /// <summary>Như <see cref="Parse"/> nhưng trả false thay vì ném lỗi.</summary>
    public static bool TryParse(string? name, out Chord chord)
    {
        chord = default;
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        string text = name.Trim();
        int letter = text[0] - 'A';
        if (letter < 0 || letter >= NaturalRoots.Length)
        {
            return false;
        }

        int root = NaturalRoots[letter];
        int pos = 1;
        if (pos < text.Length && (text[pos] == '#' || text[pos] == 'b'))
        {
            root += text[pos] == '#' ? 1 : -1;
            pos++;
        }

        bool minor = pos < text.Length && text[pos] == 'm';
        if (minor)
        {
            pos++;
        }

        if (pos != text.Length)
        {
            return false; // ký tự thừa (7, maj7, ##...) không được hỗ trợ
        }

        chord = new Chord(text, Mod12(root), minor);
        return true;
    }

    internal static int Mod12(int value) => ((value % 12) + 12) % 12;
}

/// <summary>
/// Hoà âm nền (nhạc đệm) cho một <see cref="Song"/>, chia bài thành các "đoạn hợp âm"; mỗi khi người chơi chạm sang đoạn mới
/// thì tầng App phát hợp âm của đoạn đó (Core chỉ là C# thuần, không biết âm thanh).
/// <list type="bullet">
/// <item><b>Bài có <see cref="Song.HasChords"/></b> (cách của Piano Tiles 2: phần đệm được viết sẵn trong dữ liệu bài):
/// mỗi nốt có ghi hợp âm sẽ mở một đoạn mới, các nốt không ghi tiếp tục đoạn trước đó.</item>
/// <item><b>Bài không ghi hợp âm</b> (dự phòng): chia ô nhịp 4 phách rồi tự chọn, cho từng ô nhịp, hợp âm (trong 6 hợp âm thuận
/// của giọng C) khớp nhất với giai điệu: mỗi nốt cộng điểm bằng độ dài (phách) cho hợp âm chứa nó, thêm 0,5 nếu là nốt chủ;
/// ưu tiên nhẹ C/F/G; hoà thì giữ hợp âm trước.</item>
/// </list>
/// </summary>
public sealed class SongHarmony
{
    /// <summary>Số phách mỗi ô nhịp khi tự chọn hợp âm (bài không ghi hợp âm).</summary>
    public const float BeatsPerBar = 4f;

    private static readonly Chord[] Palette =
    {
        new("C", 0, false),
        new("Dm", 2, true),
        new("Em", 4, true),
        new("F", 5, false),
        new("G", 7, false),
        new("Am", 9, true)
    };

    private static readonly float[] PrimaryBias = { 0.8f, 0f, 0f, 0.5f, 0.5f, 0f }; // theo thứ tự Palette

    private readonly Song _song;
    private readonly int[] _barOfNote;   // đoạn (trong một vòng bài) chứa nốt thứ i
    private readonly Chord[] _barChords; // hợp âm của từng đoạn

    public SongHarmony(Song song)
    {
        ArgumentNullException.ThrowIfNull(song);
        _song = song;

        int count = song.Notes.Count;
        _barOfNote = new int[count];
        float beat = 0f;
        for (int i = 0; i < count; i++)
        {
            beat += song.BeatsAt(i);
        }

        LoopBeats = beat;
        IsWrittenInSong = song.HasChords;
        _barChords = song.HasChords ? FromSongChords(song, _barOfNote) : FromMelody(song, _barOfNote);
        BarCount = _barChords.Length;
    }

    /// <summary>Tổng số phách của một vòng bài.</summary>
    public float LoopBeats { get; }

    /// <summary>Số đoạn hợp âm (ô nhịp) của một vòng bài.</summary>
    public int BarCount { get; }

    /// <summary>true = hợp âm lấy từ dữ liệu bài; false = tự chọn theo giai điệu.</summary>
    public bool IsWrittenInSong { get; }

    /// <summary>Hợp âm của đoạn thứ <paramref name="bar"/> trong một vòng bài (lặp vòng).</summary>
    public Chord ChordOfBar(int bar) => _barChords[((bar % BarCount) + BarCount) % BarCount];

    /// <summary>
    /// Mã đoạn toàn cục của nốt thứ <paramref name="noteIndex"/> (tăng dần, tiếp tục qua các vòng lặp bài).
    /// Hai nốt cùng mã nghĩa là cùng một đoạn, dùng để biết lúc nào cần đổi hợp âm.
    /// </summary>
    public int BarIdAt(int noteIndex)
    {
        int count = _song.Notes.Count;
        int local = ((noteIndex % count) + count) % count;
        int loop = (noteIndex - local) / count;
        return (loop * BarCount) + _barOfNote[local];
    }

    /// <summary>Hợp âm đệm cho nốt thứ <paramref name="noteIndex"/> (lặp vòng).</summary>
    public Chord ChordAt(int noteIndex) => ChordOfBar(BarIdAt(noteIndex));

    /// <summary>Tỉ lệ (theo phách) nốt giai điệu thuộc hợp âm đệm của nó, 0..1. Dùng để kiểm thử dữ liệu bài.</summary>
    public float ChordToneRatio()
    {
        float inside = 0f;
        for (int i = 0; i < _song.Notes.Count; i++)
        {
            if (ChordAt(i).Contains(_song.Notes[i]))
            {
                inside += _song.BeatsAt(i);
            }
        }

        return inside / LoopBeats;
    }

    private static Chord[] FromSongChords(Song song, int[] barOfNote)
    {
        var chords = new List<Chord>();
        for (int i = 0; i < song.Notes.Count; i++)
        {
            Chord? written = song.ChordChangeAt(i);
            if (written.HasValue)
            {
                chords.Add(written.Value);
            }

            barOfNote[i] = chords.Count - 1; // Song bảo đảm nốt 0 luôn có hợp âm nên luôn ≥ 0
        }

        return chords.ToArray();
    }

    private static Chord[] FromMelody(Song song, int[] barOfNote)
    {
        int count = song.Notes.Count;
        var startBeats = new float[count];
        float beat = 0f;
        for (int i = 0; i < count; i++)
        {
            startBeats[i] = beat;
            beat += song.BeatsAt(i);
        }

        int barCount = Math.Max(1, (int)MathF.Ceiling(beat / BeatsPerBar));
        var scores = new float[barCount, Palette.Length];
        for (int i = 0; i < count; i++)
        {
            int bar = Math.Min(barCount - 1, (int)(startBeats[i] / BeatsPerBar));
            barOfNote[i] = bar;
            float weight = MathF.Min(song.BeatsAt(i), BeatsPerBar);
            int note = song.Notes[i];
            for (int c = 0; c < Palette.Length; c++)
            {
                if (Palette[c].Contains(note))
                {
                    scores[bar, c] += weight;
                    if (Chord.Mod12(note) == Chord.Mod12(Palette[c].Root))
                    {
                        scores[bar, c] += 0.5f;
                    }
                }
            }
        }

        for (int bar = 0; bar < barCount; bar++)
        {
            for (int c = 0; c < Palette.Length; c++)
            {
                if (scores[bar, c] > 0f)
                {
                    scores[bar, c] += PrimaryBias[c];
                }
            }
        }

        var chords = new Chord[barCount];
        int previous = 0; // bắt đầu bằng C; ô nhịp không có nốt nào bắt đầu (nốt dài) giữ hợp âm trước nhờ "hoà thì giữ"
        for (int bar = 0; bar < barCount; bar++)
        {
            int best = previous;
            float bestScore = scores[bar, previous];
            for (int c = 0; c < Palette.Length; c++)
            {
                if (scores[bar, c] > bestScore + 1e-4f)
                {
                    best = c;
                    bestScore = scores[bar, c];
                }
            }

            chords[bar] = Palette[best];
            previous = best;
        }

        return chords;
    }
}

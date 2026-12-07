namespace PianoTiles.Core.Entities;

/// <summary>
/// Bài nhạc cho game nhịp điệu: chuỗi nốt (semitone so với nốt gốc) gán lần lượt cho các ô sinh ra.
/// Nếu có beatmap (làn + độ dài nốt tính theo phách) thì ô được sinh đúng làn và đúng khoảng cách nhịp.
/// Nếu có <c>chords</c> (phần đệm viết sẵn, song song với <c>notes</c>) thì nhạc nền đổi hợp âm đúng tại các nốt đó.
/// Dữ liệu nạp từ songs/song_*.json (không hard-code trong mã), trừ bài mặc định <see cref="Twinkle"/>.
/// </summary>
public sealed class Song
{
    private readonly int[]? _lanes;
    private readonly float[]? _beats;
    private readonly Chord?[]? _chords;

    /// <param name="name">Tên hiển thị.</param>
    /// <param name="notes">Nốt nhạc theo thứ tự.</param>
    /// <param name="lanes">Làn của từng nốt (null = không có beatmap, dùng Strategy khác chọn làn).</param>
    /// <param name="beats">Độ dài từng nốt tính theo phách, mỗi giá trị ≥ 1 (null = mọi nốt 1 phách).</param>
    /// <param name="id">Mã bài (khớp trường songId của level).</param>
    /// <param name="chords">
    /// Hợp âm đệm, song song với <paramref name="notes"/>: tên hợp âm (C, Am, F#m, Bb...) tại nốt bắt đầu đổi hợp âm,
    /// null/rỗng tại nốt giữ nguyên hợp âm trước. Phần tử đầu tiên bắt buộc có hợp âm. null = không có phần đệm viết sẵn.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Dữ liệu không hợp lệ (số phần tử lệch nhau, làn ngoài [0,3], beats &lt; 1, tên hợp âm sai, nốt đầu không có hợp âm).
    /// </exception>
    public Song(
        string name,
        IReadOnlyList<int> notes,
        IReadOnlyList<int>? lanes = null,
        IReadOnlyList<float>? beats = null,
        string id = "",
        IReadOnlyList<string?>? chords = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(notes);
        if (notes.Count == 0)
        {
            throw new ArgumentException("A song needs at least one note.", nameof(notes));
        }

        if (lanes != null)
        {
            if (lanes.Count != notes.Count)
            {
                throw new ArgumentException("Lanes must have the same length as notes.", nameof(lanes));
            }

            foreach (int lane in lanes)
            {
                if (lane < 0 || lane >= Board.LaneCount)
                {
                    throw new ArgumentException($"Lane {lane} is out of range [0, 3].", nameof(lanes));
                }
            }

            _lanes = lanes.ToArray();
        }

        if (beats != null)
        {
            if (beats.Count != notes.Count)
            {
                throw new ArgumentException("Beats must have the same length as notes.", nameof(beats));
            }

            foreach (float beat in beats)
            {
                // Mỗi ô cao 1 đơn vị nên khoảng cách giữa hai ô liên tiếp phải ≥ 1 để không chồng lên nhau.
                if (!float.IsFinite(beat) || beat < Tile.Size)
                {
                    throw new ArgumentException($"Beat length {beat} must be a finite number >= {Tile.Size}.", nameof(beats));
                }
            }

            _beats = beats.ToArray();
        }

        if (chords != null)
        {
            _chords = ParseChords(chords, notes.Count);
        }

        Id = id ?? string.Empty;
        Name = name;
        Notes = notes;
    }

    public string Id { get; }

    public string Name { get; }

    public IReadOnlyList<int> Notes { get; }

    /// <summary>Bài có phần đệm (hợp âm) viết sẵn.</summary>
    public bool HasChords => _chords != null;

    /// <summary>Bài có beatmap (làn cố định cho từng nốt).</summary>
    public bool HasBeatmap => _lanes != null;

    /// <summary>Nốt thứ <paramref name="index"/> (lặp vòng khi hết bài).</summary>
    public int NoteAt(int index) => Notes[Wrap(index)];

    /// <summary>Làn của nốt thứ <paramref name="index"/> (lặp vòng).</summary>
    /// <exception cref="InvalidOperationException">Bài không có beatmap.</exception>
    public int LaneAt(int index)
    {
        if (_lanes == null)
        {
            throw new InvalidOperationException($"Song '{Name}' has no beatmap.");
        }

        return _lanes[Wrap(index)];
    }

    /// <summary>Độ dài (phách) của nốt thứ <paramref name="index"/>; mặc định 1 phách.</summary>
    public float BeatsAt(int index) => _beats == null ? 1f : _beats[Wrap(index)];

    /// <summary>
    /// Hợp âm mới bắt đầu tại nốt thứ <paramref name="index"/> (lặp vòng); null nếu nốt này giữ hợp âm trước
    /// hoặc bài không có phần đệm viết sẵn.
    /// </summary>
    public Chord? ChordChangeAt(int index) => _chords?[Wrap(index)];

    private static Chord?[] ParseChords(IReadOnlyList<string?> chords, int noteCount)
    {
        if (chords.Count != noteCount)
        {
            throw new ArgumentException("Chords must have the same length as notes.", nameof(chords));
        }

        var parsed = new Chord?[noteCount];
        for (int i = 0; i < noteCount; i++)
        {
            string? name = chords[i];
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            if (!Chord.TryParse(name, out Chord chord))
            {
                throw new ArgumentException($"Chord '{name}' at note {i} is invalid (expected e.g. C, Am, F#m, Bb).", nameof(chords));
            }

            parsed[i] = chord;
        }

        if (!parsed[0].HasValue)
        {
            throw new ArgumentException("The first note must have a chord.", nameof(chords));
        }

        return parsed;
    }

    private int Wrap(int index)
    {
        int count = Notes.Count;
        return ((index % count) + count) % count;
    }

    /// <summary>Bài mặc định (không beatmap): Twinkle Twinkle Little Star.</summary>
    public static Song Twinkle { get; } =
        new("Twinkle Twinkle", new[] { 0, 0, 7, 7, 9, 9, 7, 5, 5, 4, 4, 2, 2, 0 }, id: "twinkle-default");
}

using System.Media;
using PianoTiles.Core.Entities;

namespace PianoTiles.App.Audio;

/// <summary>
/// Âm thanh của game, tự tổng hợp (<see cref="Synth"/>, không cần tệp âm thanh): nốt đàn, tiếng thua, tiếng thắng, nhặt item
/// (Chậm/Khiên), tiếng Khiên đỡ đòn và nhạc nền (hợp âm đệm theo <see cref="SongHarmony"/>, phát khi người chơi sang đoạn hợp âm mới).
/// Mọi âm được trộn bằng phần mềm (<see cref="VoiceMixer"/>) và phát qua MỘT luồng waveOut (<see cref="WaveOutMixer"/>), nên
/// các âm vang song song: chạm nhanh hay chạm ô item cũng không làm mất tiếng nốt. (Trước đây dùng SoundPlayer: cả chương trình chỉ
/// một kênh, âm mới huỷ âm cũ, nên nốt bị mất tiếng khi chạm nhanh — BUG-09.)
/// SFX tắt/mở bằng <see cref="Enabled"/>, BGM bằng <see cref="MusicEnabled"/>. Mọi âm được kích hoạt qua sự kiện của Core (Observer).
/// </summary>
internal sealed class AudioManager : IDisposable
{
    /// <summary>Thời gian hợp âm cũ nhỏ dần khi sang hợp âm mới (mỗi lúc chỉ một hợp âm vang).</summary>
    private const float ChordCrossfadeSeconds = 0.1f;

    /// <summary>Thời gian nhạc nền nhỏ dần khi dừng (Pause/Thắng/Thua/tắt BGM), tránh tiếng "tách".</summary>
    private const float MusicStopSeconds = 0.03f;

    private readonly VoiceMixer _mixer = new(Synth.SampleRate);
    private readonly WaveOutMixer _output;
    private readonly Dictionary<int, float[]> _notes = new();
    private readonly Dictionary<string, float[]> _effects = new();
    private readonly Dictionary<string, float[]> _chords = new();
    private readonly Dictionary<string, SoundPlayer> _fallback = new(); // chỉ dùng khi không mở được waveOut
    private float _volume = 0.6f;
    private bool _musicEnabled = true;
    private bool _musicWanted;

    public AudioManager()
    {
        _output = new WaveOutMixer(_mixer);
    }

    /// <summary>Bật/tắt hiệu ứng âm thanh (SFX, gồm cả nốt đàn).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Bật/tắt nhạc nền (BGM). Tắt sẽ dừng ngay; bật lại thì hợp âm tiếp theo sẽ vang lên ở đoạn kế.</summary>
    public bool MusicEnabled
    {
        get => _musicEnabled;
        set
        {
            _musicEnabled = value;
            if (!value)
            {
                _mixer.FadeOut(VoiceMixer.MusicGroup, MusicStopSeconds);
            }
        }
    }

    /// <summary>Âm lượng chung 0..1, áp dụng cho các âm phát sau đó.</summary>
    public float Volume
    {
        get => _volume;
        set
        {
            _volume = Math.Clamp(value, 0f, 1f);
            ClearFallback(); // WAV dự phòng có âm lượng nằm trong dữ liệu → tạo lại
        }
    }

    // ---- SFX ----

    public void PlayNote(int semitone)
    {
        if (Enabled)
        {
            PlayEffect($"note:{semitone}", NoteSamples(semitone));
        }
    }

    /// <summary>SFX thua: nốt trầm.</summary>
    public void PlayError() => PlayEffect("error", Effect("error", (110d, 320)));

    /// <summary>SFX thắng: hợp âm rải đi lên C – E – G – C.</summary>
    public void PlayWin() => PlayEffect("win", Effect("win", (523.25, 130), (659.25, 130), (783.99, 130), (1046.50, 320)));

    /// <summary>SFX nhặt ô Chậm: hai nốt đi xuống.</summary>
    public void PlaySlow() => PlayEffect("slow", Effect("slow", (698.46, 110), (440.00, 220)));

    /// <summary>SFX nhặt ô Khiên: hai nốt đi lên.</summary>
    public void PlayShield() => PlayEffect("shield", Effect("shield", (880.00, 90), (1318.51, 220)));

    /// <summary>SFX Khiên đỡ đòn: tiếng "keng" ngắn.</summary>
    public void PlayBlocked() => PlayEffect("blocked", Effect("blocked", (1760.00, 70), (1174.66, 150)));

    /// <summary>Tạo sẵn các nốt của bài để lần chạm đầu tiên không phải chờ tổng hợp.</summary>
    public void PrepareNotes(IEnumerable<int> semitones)
    {
        ArgumentNullException.ThrowIfNull(semitones);
        foreach (int semitone in semitones)
        {
            NoteSamples(semitone);
        }
    }

    // ---- BGM (nhạc đệm theo bài) ----

    /// <summary>Tạo sẵn các hợp âm của bài để lần phát đầu không bị trễ.</summary>
    public void PrepareMusic(SongHarmony harmony)
    {
        ArgumentNullException.ThrowIfNull(harmony);
        for (int bar = 0; bar < harmony.BarCount; bar++)
        {
            ChordSamples(harmony.ChordOfBar(bar));
        }
    }

    /// <summary>Phát hợp âm đệm (gọi khi người chơi sang đoạn hợp âm mới); hợp âm cũ nhỏ dần trong 0,1 s.</summary>
    public void PlayChord(Chord chord)
    {
        if (!_musicEnabled || !_musicWanted || !_output.IsAvailable)
        {
            return; // chế độ dự phòng SoundPlayer chỉ có một kênh: bỏ nhạc nền để không cắt tiếng nốt
        }

        _mixer.FadeOut(VoiceMixer.MusicGroup, ChordCrossfadeSeconds);
        _mixer.Play(ChordSamples(chord), _volume, VoiceMixer.MusicGroup);
    }

    /// <summary>Ván chơi cần nhạc nền (gọi khi vào trạng thái Playing).</summary>
    public void StartMusic() => _musicWanted = true;

    /// <summary>Ván chơi không còn cần nhạc nền (Pause/Thắng/Thua/thoát màn).</summary>
    public void StopMusic()
    {
        _musicWanted = false;
        _mixer.FadeOut(VoiceMixer.MusicGroup, MusicStopSeconds);
    }

    public void Dispose()
    {
        _output.Dispose();
        ClearFallback();
    }

    private void PlayEffect(string key, float[] samples)
    {
        if (!Enabled)
        {
            return;
        }

        if (_output.IsAvailable)
        {
            _mixer.Play(samples, _volume, VoiceMixer.EffectsGroup);
            return;
        }

        // Dự phòng: không mở được waveOut → SoundPlayer (một kênh, như bản cũ).
        if (!_fallback.TryGetValue(key, out SoundPlayer? player))
        {
            player = new SoundPlayer(new MemoryStream(Synth.ToWav(samples, _volume)));
            player.Load();
            _fallback[key] = player;
        }

        player.Play();
    }

    private float[] NoteSamples(int semitone)
    {
        if (!_notes.TryGetValue(semitone, out float[]? samples))
        {
            samples = Synth.NoteWave(semitone);
            _notes[semitone] = samples;
        }

        return samples;
    }

    private float[] Effect(string key, params (double Frequency, int DurationMs)[] tones)
    {
        if (!_effects.TryGetValue(key, out float[]? samples))
        {
            samples = Synth.Tones(tones);
            _effects[key] = samples;
        }

        return samples;
    }

    private float[] ChordSamples(Chord chord)
    {
        if (!_chords.TryGetValue(chord.Name, out float[]? samples))
        {
            samples = Synth.ChordWave(chord);
            _chords[chord.Name] = samples;
        }

        return samples;
    }

    private void ClearFallback()
    {
        foreach (SoundPlayer player in _fallback.Values)
        {
            player.Dispose();
        }

        _fallback.Clear();
    }
}

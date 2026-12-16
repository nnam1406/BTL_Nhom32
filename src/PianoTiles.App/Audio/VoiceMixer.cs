namespace PianoTiles.App.Audio;

/// <summary>
/// Bộ trộn phần mềm: giữ danh sách "giọng" đang phát (nốt, hiệu ứng, hợp âm) và cộng chúng vào từng khối mẫu.
/// Khác <see cref="System.Media.SoundPlayer"/> (cả chương trình chỉ một kênh, âm mới huỷ âm cũ), ở đây mọi âm phát song song
/// nên không nốt nào bị mất khi chạm nhanh hoặc khi tiếng item vang cùng lúc với nốt.
/// Thread-safe: <see cref="Play"/>/<see cref="FadeOut"/> gọi từ luồng giao diện, <see cref="Render"/> từ luồng âm thanh.
/// </summary>
internal sealed class VoiceMixer
{
    /// <summary>Nhóm âm: nốt/hiệu ứng.</summary>
    public const int EffectsGroup = 0;

    /// <summary>Nhóm âm: nhạc nền (hợp âm đệm).</summary>
    public const int MusicGroup = 1;

    /// <summary>Số giọng tối đa; vượt quá thì bỏ giọng cũ nhất (đã gần tắt) để không quá tải.</summary>
    public const int MaxVoices = 24;

    private readonly object _gate = new();
    private readonly List<Voice> _voices = new();
    private readonly int _sampleRate;

    public VoiceMixer(int sampleRate)
    {
        if (sampleRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate), sampleRate, "Must be > 0.");
        }

        _sampleRate = sampleRate;
    }

    /// <summary>Số giọng đang phát (để kiểm thử/chẩn đoán).</summary>
    public int ActiveVoices
    {
        get
        {
            lock (_gate)
            {
                return _voices.Count;
            }
        }
    }

    /// <summary>Thêm một âm, bắt đầu ở khối mẫu kế tiếp.</summary>
    public void Play(float[] samples, float gain, int group)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (samples.Length == 0 || gain <= 0f)
        {
            return;
        }

        lock (_gate)
        {
            if (_voices.Count >= MaxVoices)
            {
                _voices.RemoveAt(0);
            }

            _voices.Add(new Voice(samples, gain, group));
        }
    }

    /// <summary>Làm nhỏ dần (tuyến tính) rồi bỏ mọi âm thuộc <paramref name="group"/> trong <paramref name="seconds"/> giây.</summary>
    public void FadeOut(int group, float seconds)
    {
        int length = Math.Max(1, (int)(seconds * _sampleRate));
        lock (_gate)
        {
            foreach (Voice voice in _voices)
            {
                if (voice.Group == group && voice.FadeRemaining < 0)
                {
                    voice.FadeLength = length;
                    voice.FadeRemaining = length;
                }
            }
        }
    }

    /// <summary>Trộn <paramref name="buffer"/>.Length mẫu kế tiếp (ghi đè buffer), bỏ các âm đã phát xong.</summary>
    public void Render(float[] buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        Array.Clear(buffer);
        lock (_gate)
        {
            for (int v = _voices.Count - 1; v >= 0; v--)
            {
                Voice voice = _voices[v];
                int count = Math.Min(buffer.Length, voice.Samples.Length - voice.Position);
                for (int i = 0; i < count; i++)
                {
                    float gain = voice.Gain;
                    if (voice.FadeRemaining >= 0)
                    {
                        if (voice.FadeRemaining == 0)
                        {
                            voice.Position = voice.Samples.Length; // đã nhỏ dần hết
                            break;
                        }

                        gain *= voice.FadeRemaining / (float)voice.FadeLength;
                        voice.FadeRemaining--;
                    }

                    buffer[i] += voice.Samples[voice.Position + i] * gain;
                }

                if (voice.Position < voice.Samples.Length)
                {
                    voice.Position += count;
                }

                if (voice.Position >= voice.Samples.Length)
                {
                    _voices.RemoveAt(v);
                }
            }
        }

        for (int i = 0; i < buffer.Length; i++)
        {
            buffer[i] = SoftClip(buffer[i]);
        }
    }

    /// <summary>
    /// Giới hạn mềm: |x| ≤ 0,5 giữ nguyên; trên đó nén dần về ±1 (liên tục, cùng độ dốc tại 0,5) để nhiều âm cộng lại
    /// không bị cắt thô gây rè.
    /// </summary>
    public static float SoftClip(float x)
    {
        const float knee = 0.5f;
        float magnitude = MathF.Abs(x);
        if (magnitude <= knee)
        {
            return x;
        }

        float compressed = knee + ((1f - knee) * MathF.Tanh((magnitude - knee) / (1f - knee)));
        return MathF.CopySign(compressed, x);
    }

    private sealed class Voice
    {
        public Voice(float[] samples, float gain, int group)
        {
            Samples = samples;
            Gain = gain;
            Group = group;
        }

        public float[] Samples { get; }

        public float Gain { get; }

        public int Group { get; }

        public int Position { get; set; }

        public int FadeLength { get; set; }

        /// <summary>-1 = không nhỏ dần; ≥ 0 = số mẫu còn lại trước khi tắt hẳn.</summary>
        public int FadeRemaining { get; set; } = -1;
    }
}

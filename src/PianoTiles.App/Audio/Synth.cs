using System.Text;
using PianoTiles.Core.Entities;

namespace PianoTiles.App.Audio;

/// <summary>
/// Tổng hợp dạng sóng (mono, float −1..1, <see cref="SampleRate"/> Hz) cho nốt, hiệu ứng và hợp âm đệm. Không phụ thuộc thiết bị:
/// <see cref="WaveOutMixer"/> trộn các mảng này; khi không mở được thiết bị thì <see cref="ToWav"/> đổi sang WAV cho SoundPlayer.
/// Âm lượng KHÔNG nằm trong mẫu (áp dụng lúc phát) nên đổi âm lượng không phải tổng hợp lại.
/// </summary>
internal static class Synth
{
    public const int SampleRate = 22050;
    private const double BaseFrequency = 261.63; // C4

    // Nốt / hiệu ứng: âm cơ bản + 2 hài âm nhẹ (giống đàn hơn sóng sin trơn), 5 ms vào, 15 ms nhỏ dần ở cuối (không "bụp").
    private const double NoteLevel = 0.6d;
    private const double NoteAttackSeconds = 0.005d;
    private const double NoteReleaseSeconds = 0.015d;
    private static readonly double[] NoteHarmonics = { 1.0d, 0.35d, 0.15d };
    private static readonly double NoteHarmonicSum = NoteHarmonics.Sum();

    // Hợp âm đệm: nốt trầm nhẹ + hợp âm ba, hài bậc 2, ngân ~1,2 s, chỉ to khoảng một nửa giai điệu.
    public const double ChordSeconds = 1.2d;
    private const double ChordDecay = 2.2d;
    private const double ChordLevel = 0.35d;
    private const double SecondHarmonic = 0.25d;
    private static readonly double[] ChordGains = { 0.3d, 0.5d, 0.4d, 0.4d }; // trầm, chủ, ba, năm

    public static double Frequency(int semitone) => BaseFrequency * Math.Pow(2d, semitone / 12d);

    /// <summary>Nốt đàn 260 ms của cao độ <paramref name="semitone"/> (so với C4).</summary>
    public static float[] NoteWave(int semitone) => Tones((Frequency(semitone), 260));

    /// <summary>Chuỗi nốt nối tiếp (dùng cho SFX thắng/thua/item), mỗi nốt có đường bao tắt dần riêng.</summary>
    public static float[] Tones(params (double Frequency, int DurationMs)[] tones)
    {
        int total = 0;
        foreach ((double _, int durationMs) in tones)
        {
            total += SampleRate * durationMs / 1000;
        }

        var samples = new float[total];
        int offset = 0;
        foreach ((double frequency, int durationMs) in tones)
        {
            int count = SampleRate * durationMs / 1000;
            double seconds = durationMs / 1000d;
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)SampleRate;
                double envelope = Math.Exp(-5d * t / seconds);
                double fade = Math.Max(0d, Math.Min(1d, Math.Min(t / NoteAttackSeconds, (seconds - t) / NoteReleaseSeconds)));
                double tone = 0d;
                for (int h = 0; h < NoteHarmonics.Length; h++)
                {
                    tone += NoteHarmonics[h] * Math.Sin(2d * Math.PI * frequency * (h + 1) * t);
                }

                samples[offset + i] = (float)(tone / NoteHarmonicSum * envelope * fade * NoteLevel);
            }

            offset += count;
        }

        return samples;
    }

    /// <summary>Hợp âm đệm: nốt trầm (một quãng tám dưới) + ba nốt hợp âm, có fade vào/ra tránh tiếng "tách".</summary>
    public static float[] ChordWave(Chord chord)
    {
        double[] voices =
        {
            Frequency(chord.Root - 12),
            Frequency(chord.Root),
            Frequency(chord.Third),
            Frequency(chord.Fifth)
        };
        double gainSum = ChordGains.Sum();

        var samples = new float[(int)(SampleRate * ChordSeconds)];
        for (int i = 0; i < samples.Length; i++)
        {
            double t = i / (double)SampleRate;
            double fade = Math.Min(1d, Math.Min(t / 0.02d, (ChordSeconds - t) / 0.3d));
            double sum = 0d;
            for (int v = 0; v < voices.Length; v++)
            {
                double phase = 2d * Math.PI * voices[v] * t;
                sum += ChordGains[v] * (Math.Sin(phase) + (SecondHarmonic * Math.Sin(2d * phase)));
            }

            samples[i] = (float)(sum / gainSum / (1d + SecondHarmonic) * fade * Math.Exp(-ChordDecay * t) * ChordLevel);
        }

        return samples;
    }

    /// <summary>Đóng gói mẫu thành tệp WAV PCM 16-bit mono (chế độ dự phòng SoundPlayer).</summary>
    public static byte[] ToWav(float[] samples, float gain)
    {
        int dataSize = samples.Length * 2;
        using var stream = new MemoryStream(44 + dataSize);
        using var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + dataSize);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1);            // PCM
        writer.Write((short)1);            // mono
        writer.Write(SampleRate);
        writer.Write(SampleRate * 2);      // byte rate
        writer.Write((short)2);            // block align
        writer.Write((short)16);           // bits per sample
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(dataSize);
        foreach (float sample in samples)
        {
            writer.Write(ToPcm16(sample * gain));
        }

        writer.Flush();
        return stream.ToArray();
    }

    public static short ToPcm16(float sample) => (short)Math.Round(Math.Clamp(sample, -1f, 1f) * short.MaxValue);
}

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PianoTiles.App.Audio;

/// <summary>
/// Phát liên tục đầu ra của <see cref="VoiceMixer"/> ra loa qua waveOut (winmm, có sẵn trên mọi Windows, không cần thư viện ngoài).
/// Một luồng nền giữ <see cref="BufferCount"/> khối ~11,6 ms luôn xếp hàng trong driver: khối nào phát xong (WHDR_DONE) thì
/// trộn khối kế tiếp và gửi lại. Độ trễ tối đa ≈ <see cref="BufferCount"/> × 11,6 ms ≈ 46 ms.
/// Không mở được thiết bị (máy không có loa, driver lỗi...) thì <see cref="IsAvailable"/> = false và game vẫn chạy.
/// </summary>
internal sealed class WaveOutMixer : IDisposable
{
    private const int BufferSamples = 256;
    private const int BufferCount = 4;
    private const uint WaveMapper = uint.MaxValue; // WAVE_MAPPER: thiết bị mặc định
    private const uint CallbackEvent = 0x00050000; // CALLBACK_EVENT
    private const int WhdrDone = 0x00000001;

    private readonly VoiceMixer _mixer;
    private readonly AutoResetEvent _bufferDone = new(false);
    private readonly IntPtr[] _headers = new IntPtr[BufferCount];
    private readonly IntPtr[] _data = new IntPtr[BufferCount];
    private readonly bool[] _prepared = new bool[BufferCount];
    private readonly float[] _mix = new float[BufferSamples];
    private readonly short[] _pcm = new short[BufferSamples];
    private readonly int _headerSize = Marshal.SizeOf<WaveHeader>();
    private readonly int _flagsOffset = (int)Marshal.OffsetOf<WaveHeader>(nameof(WaveHeader.Flags));
    private readonly Thread? _thread;
    private IntPtr _device;
    private volatile bool _running;
    private bool _disposed;

    public WaveOutMixer(VoiceMixer mixer)
    {
        ArgumentNullException.ThrowIfNull(mixer);
        _mixer = mixer;

        var format = new WaveFormat
        {
            FormatTag = 1, // PCM
            Channels = 1,
            SamplesPerSec = Synth.SampleRate,
            AvgBytesPerSec = Synth.SampleRate * 2,
            BlockAlign = 2,
            BitsPerSample = 16,
            ExtraSize = 0
        };

        try
        {
            int result = NativeMethods.waveOutOpen(
                out _device, WaveMapper, ref format, _bufferDone.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, CallbackEvent);
            if (result != 0)
            {
                _device = IntPtr.Zero;
                Fail($"waveOutOpen failed (MMRESULT {result})");
                return;
            }

            for (int i = 0; i < BufferCount; i++)
            {
                _data[i] = Marshal.AllocHGlobal(BufferSamples * sizeof(short));
                _headers[i] = Marshal.AllocHGlobal(_headerSize);
                var header = new WaveHeader { Data = _data[i], BufferLength = BufferSamples * sizeof(short) };
                Marshal.StructureToPtr(header, _headers[i], fDeleteOld: false);
                result = NativeMethods.waveOutPrepareHeader(_device, _headers[i], _headerSize);
                if (result != 0)
                {
                    Fail($"waveOutPrepareHeader failed (MMRESULT {result})");
                    Release();
                    return;
                }

                _prepared[i] = true;
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            Fail($"winmm is not available: {ex.Message}");
            Release();
            return;
        }

        _running = true;
        IsAvailable = true;
        _thread = new Thread(Run) { IsBackground = true, Name = "WaveOutMixer", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    /// <summary>true nếu đã mở được thiết bị và đang phát.</summary>
    public bool IsAvailable { get; private set; }

    /// <summary>Lỗi gần nhất (rỗng nếu không có), cũng được ghi vào %TEMP%\pianotiles_audio.log.</summary>
    public string LastError { get; private set; } = string.Empty;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _running = false;
        _bufferDone.Set();
        _thread?.Join(1000);
        Release();
        _bufferDone.Dispose();
    }

    private void Run()
    {
        for (int i = 0; i < BufferCount; i++)
        {
            Submit(i);
        }

        while (_running)
        {
            _bufferDone.WaitOne(20);
            for (int i = 0; i < BufferCount && _running; i++)
            {
                // Nội dung được trộn lúc gửi, nên dù khối nào xong trước, âm thanh vẫn liền mạch theo thứ tự gửi.
                int flags = Marshal.ReadInt32(_headers[i], _flagsOffset);
                if ((flags & WhdrDone) != 0)
                {
                    Submit(i);
                }
            }
        }
    }

    private void Submit(int index)
    {
        _mixer.Render(_mix);
        for (int i = 0; i < BufferSamples; i++)
        {
            _pcm[i] = Synth.ToPcm16(_mix[i]);
        }

        Marshal.Copy(_pcm, 0, _data[index], BufferSamples);
        int result = NativeMethods.waveOutWrite(_device, _headers[index], _headerSize);
        if (result != 0)
        {
            Log($"waveOutWrite failed (MMRESULT {result})");
        }
    }

    private void Release()
    {
        if (_device != IntPtr.Zero)
        {
            NativeMethods.waveOutReset(_device); // trả mọi khối đang xếp hàng về (WHDR_DONE) để unprepare được
            for (int i = 0; i < BufferCount; i++)
            {
                if (_prepared[i])
                {
                    NativeMethods.waveOutUnprepareHeader(_device, _headers[i], _headerSize);
                    _prepared[i] = false;
                }
            }

            NativeMethods.waveOutClose(_device);
            _device = IntPtr.Zero;
        }

        for (int i = 0; i < BufferCount; i++)
        {
            if (_headers[i] != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_headers[i]);
                _headers[i] = IntPtr.Zero;
            }

            if (_data[i] != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_data[i]);
                _data[i] = IntPtr.Zero;
            }
        }

        IsAvailable = false;
    }

    private void Fail(string message)
    {
        IsAvailable = false;
        Log($"Audio disabled: {message}");
    }

    /// <summary>Ghi lỗi ra Debug và %TEMP%\pianotiles_audio.log để dễ tìm nguyên nhân khi không có tiếng.</summary>
    private void Log(string message)
    {
        LastError = message;
        Debug.WriteLine(message);
        try
        {
            File.AppendAllText(Path.Combine(Path.GetTempPath(), "pianotiles_audio.log"), $"{DateTime.Now:HH:mm:ss} {message}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Audio: cannot write log: {ex.Message}");
        }
    }

    /// <summary>WAVEFORMATEX (mmeapi.h), đóng gói 2 byte như khai báo gốc.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormat
    {
        public ushort FormatTag;
        public ushort Channels;
        public int SamplesPerSec;
        public int AvgBytesPerSec;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort ExtraSize;
    }

    /// <summary>WAVEHDR (mmeapi.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHeader
    {
        public IntPtr Data;
        public int BufferLength;
        public int BytesRecorded;
        public IntPtr User;
        public int Flags;
        public int Loops;
        public IntPtr Next;
        public IntPtr Reserved;
    }

    private static class NativeMethods
    {
        [DllImport("winmm.dll")]
        public static extern int waveOutOpen(out IntPtr waveOut, uint deviceId, ref WaveFormat format, IntPtr callback, IntPtr instance, uint flags);

        [DllImport("winmm.dll")]
        public static extern int waveOutPrepareHeader(IntPtr waveOut, IntPtr header, int headerSize);

        [DllImport("winmm.dll")]
        public static extern int waveOutUnprepareHeader(IntPtr waveOut, IntPtr header, int headerSize);

        [DllImport("winmm.dll")]
        public static extern int waveOutWrite(IntPtr waveOut, IntPtr header, int headerSize);

        [DllImport("winmm.dll")]
        public static extern int waveOutReset(IntPtr waveOut);

        [DllImport("winmm.dll")]
        public static extern int waveOutClose(IntPtr waveOut);
    }
}

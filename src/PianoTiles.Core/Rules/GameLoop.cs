using PianoTiles.Core.Interfaces;

namespace PianoTiles.Core.Rules;

/// <summary>
/// Vòng lặp trò chơi Input → Fixed Update(dt) → (Render do View đảm nhiệm).
/// Dùng Fixed Timestep để tốc độ rơi giống nhau trên mọi cấu hình FPS.
/// </summary>
public sealed class GameLoop
{
    public const float DefaultFixedStep = 1f / 60f;

    /// <summary>Giới hạn thời gian một khung để tránh "spiral of death" khi máy bị đứng hình.</summary>
    public const float MaxFrameTime = 0.25f;

    private readonly GameSession _session;
    private readonly IInputProvider _input;
    private readonly float _fixedStep;
    private float _accumulator;

    public GameLoop(GameSession session, IInputProvider input, float fixedStep = DefaultFixedStep)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(input);
        if (fixedStep <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(fixedStep), fixedStep, "fixedStep must be > 0.");
        }

        _session = session;
        _input = input;
        _fixedStep = fixedStep;
    }

    /// <summary>Xử lý một khung hình thực. Trả về số bước Update cố định đã chạy.</summary>
    public int Tick(float frameTime)
    {
        while (_input.TryDequeue(out IGameCommand? command))
        {
            command.Execute(_session);
        }

        _accumulator += Math.Min(Math.Max(frameTime, 0f), MaxFrameTime);

        int steps = 0;
        while (_accumulator >= _fixedStep)
        {
            _session.Update(_fixedStep);
            _accumulator -= _fixedStep;
            steps++;
        }

        return steps;
    }
}

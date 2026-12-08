namespace PianoTiles.Core.Rules;

/// <summary>R6: speed = min(MaxSpeed, BaseSpeed + SpeedStep × tilesHit). Bất biến: Speed &gt; 0.</summary>
public sealed class SpeedController
{
    public SpeedController(float baseSpeed, float speedStep, float maxSpeed)
    {
        if (baseSpeed <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(baseSpeed), baseSpeed, "baseSpeed must be > 0.");
        }

        if (speedStep < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(speedStep), speedStep, "speedStep must be >= 0.");
        }

        if (maxSpeed < baseSpeed)
        {
            throw new ArgumentOutOfRangeException(nameof(maxSpeed), maxSpeed, "maxSpeed must be >= baseSpeed.");
        }

        BaseSpeed = baseSpeed;
        SpeedStep = speedStep;
        MaxSpeed = maxSpeed;
    }

    public float BaseSpeed { get; }
    public float SpeedStep { get; }
    public float MaxSpeed { get; }

    public float SpeedAt(int tilesHit) =>
        MathF.Min(MaxSpeed, BaseSpeed + (SpeedStep * Math.Max(0, tilesHit)));
}

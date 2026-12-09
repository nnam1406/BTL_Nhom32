using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;

namespace PianoTiles.Core.AI;

/// <summary>Sinh làn ngẫu nhiên, không cho trùng một làn quá <c>maxSameLaneRun</c> lần liên tiếp.</summary>
public sealed class RandomSpawnStrategy : ISpawnStrategy
{
    private readonly Random _random;
    private readonly TileKindPicker _picker;
    private readonly int _maxSameLaneRun;
    private int _lastLane = -1;
    private int _run;

    public RandomSpawnStrategy(
        int? seed = null,
        double goldenChance = 0d,
        int maxSameLaneRun = 2,
        double slowChance = 0d,
        double shieldChance = 0d,
        IReadOnlyDictionary<string, double>? extraChances = null)
    {
        if (maxSameLaneRun < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxSameLaneRun), maxSameLaneRun, "Must be >= 1.");
        }

        _random = seed.HasValue ? new Random(seed.Value) : new Random();
        _picker = new TileKindPicker(_random, goldenChance, slowChance, shieldChance, extraChances);
        _maxSameLaneRun = maxSameLaneRun;
    }

    public int Position { get; private set; }

    public SpawnInfo Next()
    {
        int lane;
        do
        {
            lane = _random.Next(Board.LaneCount);
        }
        while (lane == _lastLane && _run >= _maxSameLaneRun);

        _run = lane == _lastLane ? _run + 1 : 1;
        _lastLane = lane;
        Position++;

        return new SpawnInfo(lane, _picker.Pick());
    }

    public void Seek(int position)
    {
        if (position < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "Must be >= 0.");
        }

        Position = position;
    }
}

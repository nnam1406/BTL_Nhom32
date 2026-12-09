using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;

namespace PianoTiles.Core.AI;

/// <summary>Sinh làn theo một dãy cố định lặp vòng (bài nhạc cố định, dễ tái lập).</summary>
public sealed class PatternSpawnStrategy : ISpawnStrategy
{
    private readonly int[] _lanes;

    public PatternSpawnStrategy(IReadOnlyList<int> lanes)
    {
        ArgumentNullException.ThrowIfNull(lanes);
        if (lanes.Count == 0)
        {
            throw new ArgumentException("Pattern must not be empty.", nameof(lanes));
        }

        foreach (int lane in lanes)
        {
            if (lane < 0 || lane >= Board.LaneCount)
            {
                throw new ArgumentOutOfRangeException(nameof(lanes), lane, "Lane must be within [0, 3].");
            }
        }

        _lanes = lanes.ToArray();
    }

    public int Position { get; private set; }

    public SpawnInfo Next()
    {
        int lane = _lanes[Position % _lanes.Length];
        Position++;
        return new SpawnInfo(lane, TileKinds.Normal);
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

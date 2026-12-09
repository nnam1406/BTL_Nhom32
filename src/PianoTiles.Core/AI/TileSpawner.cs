using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;

namespace PianoTiles.Core.AI;

/// <summary>
/// TT3 – Sinh ô: ô mới được đặt phía trên ô cao nhất hiện có, cách đúng <c>strategy.NextGap</c> (mặc định 1 ô;
/// chiến lược Beatmap dùng độ dài nốt để tạo nhịp); mỗi lần sinh O(1).
/// </summary>
public sealed class TileSpawner
{
    /// <summary>Ô đầu tiên của ván đặt ở Y này để người chơi có thời gian phản ứng.</summary>
    public const float FirstTileY = 1f;

    /// <summary>Sinh thêm ô khi vị trí kế tiếp còn ≥ giới hạn này (ngay phía trên mép trên bàn).</summary>
    public const float TopLimit = -Tile.Size;

    private readonly ISpawnStrategy _strategy;
    private readonly ITileFactory _factory;
    private readonly Song _song;
    private readonly int _totalTiles;

    public TileSpawner(ISpawnStrategy strategy, ITileFactory factory, Song song, int totalTiles)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(song);
        if (totalTiles < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalTiles), totalTiles, "Must be >= 0.");
        }

        _strategy = strategy;
        _factory = factory;
        _song = song;
        _totalTiles = totalTiles;
    }

    public int SpawnedCount { get; private set; }

    /// <summary>totalTiles = 0 nghĩa là vô hạn.</summary>
    public bool CanSpawn => _totalTiles == 0 || SpawnedCount < _totalTiles;

    public void TopUp(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        float nextY = board.IsEmpty ? FirstTileY : board.TopY - _strategy.NextGap;
        while (CanSpawn && nextY >= TopLimit)
        {
            SpawnInfo info = _strategy.Next();
            Tile tile = _factory.Create(info.Kind, info.Lane, nextY, _song.NoteAt(SpawnedCount));
            board.Add(tile);
            SpawnedCount++;
            nextY -= _strategy.NextGap;
        }
    }

    public void Reset() => SpawnedCount = 0;

    internal void Restore(int spawnedCount)
    {
        if (spawnedCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(spawnedCount), spawnedCount, "Must be >= 0.");
        }

        SpawnedCount = spawnedCount;
    }
}

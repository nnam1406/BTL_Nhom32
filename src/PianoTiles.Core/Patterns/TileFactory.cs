using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;

namespace PianoTiles.Core.Patterns;

/// <summary>
/// Factory Method: tạo ô theo định danh loại, không dùng switch. Mỗi loại có một <see cref="ObjectPool{T}"/> riêng.
/// Thêm loại ô mới: viết lớp <see cref="Tile"/> mới rồi gọi <see cref="Register"/> — không sửa lớp cũ, không sửa enum (OCP).
/// </summary>
public sealed class TileFactory : ITileFactory
{
    // Không phân biệt hoa/thường để đọc được tệp lưu cũ (ví dụ "Normal").
    private readonly Dictionary<string, ObjectPool<Tile>> _pools = new(StringComparer.OrdinalIgnoreCase);

    public TileFactory()
    {
        Register(TileKinds.Normal, () => new NormalTile());
        Register(TileKinds.Golden, () => new GoldenTile());
        Register(TileKinds.Slow, () => new SlowTile());
        Register(TileKinds.Shield, () => new ShieldTile());
    }

    public int TotalCreated => _pools.Values.Sum(pool => pool.TotalCreated);

    public void Register(string kind, Func<Tile> creator)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        ArgumentNullException.ThrowIfNull(creator);
        _pools[kind] = new ObjectPool<Tile>(creator);
    }

    public bool IsRegistered(string kind) => !string.IsNullOrWhiteSpace(kind) && _pools.ContainsKey(kind);

    public Tile Create(string kind, int lane, float y, int note)
    {
        if (!IsRegistered(kind))
        {
            throw new ArgumentException($"Tile kind '{kind}' is not registered.", nameof(kind));
        }

        Tile tile = _pools[kind].Get();
        tile.Initialize(lane, y, note);
        return tile;
    }

    public void Release(Tile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        if (_pools.TryGetValue(tile.Kind, out ObjectPool<Tile>? pool))
        {
            pool.Release(tile);
        }
    }
}

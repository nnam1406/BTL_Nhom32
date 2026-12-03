namespace PianoTiles.Core.Entities;

/// <summary>Một làn của bàn chơi, giữ hàng đợi các ô CHƯA chạm (ô thấp nhất ở đầu hàng đợi).</summary>
public sealed class Lane
{
    private readonly Queue<Tile> _pending = new();

    public Lane(int index)
    {
        if (index < 0 || index >= Board.LaneCount)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Lane index must be within [0, 3].");
        }

        Index = index;
    }

    public int Index { get; }

    public IReadOnlyCollection<Tile> Pending => _pending;

    internal void Enqueue(Tile tile)
    {
        if (tile.Lane != Index)
        {
            throw new InvalidOperationException($"Tile of lane {tile.Lane} cannot be queued in lane {Index}.");
        }

        _pending.Enqueue(tile);
    }

    internal Tile? Peek() => _pending.TryPeek(out Tile? tile) ? tile : null;

    internal Tile Dequeue() => _pending.Dequeue();

    internal void Clear() => _pending.Clear();
}

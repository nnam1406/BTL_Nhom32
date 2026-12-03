namespace PianoTiles.Core.Entities;

/// <summary>Bàn chơi 4 làn (Composition với <see cref="Lane"/>) và các ô đang hoạt động.</summary>
public sealed class Board
{
    public const int LaneCount = 4;
    public const float DefaultHeight = 4f;

    private readonly List<Tile> _active = new();
    private readonly Lane[] _lanes = new Lane[LaneCount];

    public Board(float height = DefaultHeight)
    {
        if (height <= Tile.Size)
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "Board must be taller than one tile.");
        }

        Height = height;
        for (int i = 0; i < LaneCount; i++)
        {
            _lanes[i] = new Lane(i);
        }
    }

    /// <summary>Chiều cao bàn chơi (đơn vị ô). Vạch đáy nằm tại Y = Height.</summary>
    public float Height { get; }

    public IReadOnlyList<Lane> Lanes => _lanes;

    public IReadOnlyList<Tile> ActiveTiles => _active;

    public bool IsEmpty => _active.Count == 0;

    /// <summary>Y nhỏ nhất (cao nhất trên màn hình) trong các ô đang hoạt động; NaN nếu bàn trống.</summary>
    public float TopY
    {
        get
        {
            if (_active.Count == 0)
            {
                return float.NaN;
            }

            float top = float.MaxValue;
            foreach (Tile tile in _active)
            {
                if (tile.Y < top)
                {
                    top = tile.Y;
                }
            }

            return top;
        }
    }

    public void Add(Tile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        _active.Add(tile);
        if (!tile.IsHit)
        {
            _lanes[tile.Lane].Enqueue(tile);
        }
    }

    /// <summary>Cập nhật mọi ô theo deltaTime (gọi đa hình <see cref="Tile.Update"/>).</summary>
    public void Advance(float deltaTime, float speed)
    {
        foreach (Tile tile in _active)
        {
            tile.Update(deltaTime, speed);
        }
    }

    /// <summary>Ô mục tiêu = ô chưa chạm THẤP NHẤT trên toàn bàn (O(LaneCount) = O(1)).</summary>
    public Tile? PeekTarget()
    {
        Tile? best = null;
        foreach (Lane lane in _lanes)
        {
            Tile? candidate = lane.Peek();
            if (candidate != null && (best == null || candidate.Y > best.Y))
            {
                best = candidate;
            }
        }

        return best;
    }

    public void MarkHit(Tile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        Lane lane = _lanes[tile.Lane];
        if (!ReferenceEquals(lane.Peek(), tile))
        {
            throw new InvalidOperationException("Only the lowest pending tile of a lane can be hit.");
        }

        lane.Dequeue();
        tile.MarkHit();
    }

    /// <summary>Trả về ô bị lỡ (ô mục tiêu đã chạm vạch đáy), hoặc null.</summary>
    public Tile? FindMissed()
    {
        Tile? target = PeekTarget();
        return target != null && target.Y >= Height ? target : null;
    }

    /// <summary>Gỡ các ô đã chạm và đã rời khỏi bàn; gọi <paramref name="onRemoved"/> để trả về pool.</summary>
    public int RemoveExited(Action<Tile> onRemoved)
    {
        ArgumentNullException.ThrowIfNull(onRemoved);
        int removed = 0;
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Tile tile = _active[i];
            if (tile.IsHit && tile.Y >= Height)
            {
                _active.RemoveAt(i);
                onRemoved(tile);
                removed++;
            }
        }

        return removed;
    }

    public void Clear(Action<Tile> onRemoved)
    {
        ArgumentNullException.ThrowIfNull(onRemoved);
        foreach (Tile tile in _active)
        {
            onRemoved(tile);
        }

        _active.Clear();
        foreach (Lane lane in _lanes)
        {
            lane.Clear();
        }
    }
}

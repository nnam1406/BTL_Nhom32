using PianoTiles.Core.Interfaces;

namespace PianoTiles.Core.Entities;

/// <summary>
/// Ô đen rơi xuống. Hệ toạ độ đơn vị bàn chơi: Y = 0 là mép trên, Y = Board.Height là vạch đáy;
/// ô chiếm đoạn [Y, Y + Size].
/// </summary>
public abstract class Tile
{
    /// <summary>Chiều cao của một ô (đơn vị bàn chơi).</summary>
    public const float Size = 1f;

    public int Lane { get; private set; }
    public float Y { get; private set; }
    public bool IsHit { get; private set; }

    /// <summary>Chỉ số nốt nhạc (semitone so với nốt gốc) phát khi ô được chạm.</summary>
    public int Note { get; private set; }

    /// <summary>Định danh loại ô, xem <see cref="TileKinds"/>.</summary>
    public abstract string Kind { get; }

    public abstract int BasePoints { get; }

    /// <summary>Ô đã lọt vào vùng nhìn thấy (mép dưới nằm dưới mép trên bàn chơi).</summary>
    public bool IsVisible => Y + Size > 0f;

    /// <summary>Nạp/khởi tạo lại ô (dùng cho Object Pool). Bất biến: 0 ≤ Lane &lt; 4.</summary>
    internal void Initialize(int lane, float y, int note)
    {
        if (lane < 0 || lane >= Board.LaneCount)
        {
            throw new ArgumentOutOfRangeException(nameof(lane), lane, "Lane must be within [0, 3].");
        }

        if (!float.IsFinite(y))
        {
            throw new ArgumentOutOfRangeException(nameof(y), y, "Y must be a finite number.");
        }

        Lane = lane;
        Y = y;
        Note = note;
        IsHit = false;
    }

    /// <summary>Đa hình theo khung hình: mặc định rơi thẳng xuống với vận tốc <paramref name="speed"/>.</summary>
    public virtual void Update(float deltaTime, float speed)
    {
        if (deltaTime < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "deltaTime must be >= 0.");
        }

        Y += speed * deltaTime;
    }

    /// <summary>
    /// Đa hình khi ô bị chạm đúng: mặc định không có hiệu ứng. Các ô đặc biệt (Slow, Shield) ghi đè
    /// để tác động lên ván chơi qua <see cref="IEffectTarget"/>, không cần switch theo loại ô trong GameSession.
    /// </summary>
    public virtual void OnHit(IEffectTarget target)
    {
    }

    internal void MarkHit()
    {
        if (IsHit)
        {
            throw new InvalidOperationException("Tile has already been hit.");
        }

        IsHit = true;
    }
}

using PianoTiles.Core.Entities;

namespace PianoTiles.Core.Interfaces;

/// <summary>Thông tin một ô cần sinh: làn và định danh loại ô (xem <see cref="TileKinds"/>).</summary>
public readonly record struct SpawnInfo(int Lane, string Kind);

/// <summary>Strategy Pattern: cách chọn làn/loại ô kế tiếp (và nhịp khoảng cách giữa các ô).</summary>
public interface ISpawnStrategy
{
    /// <summary>Số lần đã sinh (dùng để lưu/khôi phục tiến trình).</summary>
    int Position { get; }

    /// <summary>
    /// Khoảng cách (đơn vị bàn chơi) giữa ô cao nhất hiện có và ô sẽ được sinh tiếp theo.
    /// Mặc định đúng 1 ô (luật R1); chiến lược Beatmap trả về độ dài nốt trước đó để tạo nhịp.
    /// </summary>
    float NextGap => Tile.Size;

    SpawnInfo Next();

    void Seek(int position);
}

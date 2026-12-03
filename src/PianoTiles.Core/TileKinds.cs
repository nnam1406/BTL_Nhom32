namespace PianoTiles.Core.Entities;

/// <summary>
/// Định danh loại ô (chuỗi, không phải enum) để thêm loại mới chỉ cần: viết một lớp <see cref="Tile"/> mới
/// và <c>TileFactory.Register(id, ...)</c> tại điểm lắp ráp — không phải sửa bất kỳ lớp cũ nào (OCP).
/// </summary>
public static class TileKinds
{
    public const string Normal = "normal";
    public const string Golden = "golden";
    public const string Slow = "slow";
    public const string Shield = "shield";
}

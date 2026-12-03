namespace PianoTiles.Core.Entities;

/// <summary>Ô vàng thưởng: 3 điểm. Minh hoạ đa hình/LSP (thay thế được cho <see cref="NormalTile"/>).</summary>
public sealed class GoldenTile : Tile
{
    public override string Kind => TileKinds.Golden;
    public override int BasePoints => 3;
}

namespace PianoTiles.Core.Entities;

/// <summary>Ô đen thường: 1 điểm.</summary>
public sealed class NormalTile : Tile
{
    public override string Kind => TileKinds.Normal;
    public override int BasePoints => 1;
}

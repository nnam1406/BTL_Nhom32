using PianoTiles.Core.Interfaces;

namespace PianoTiles.Core.Entities;

/// <summary>
/// Ô "Khiên": chạm đúng sẽ nhận một Khiên đỡ đúng một lần chạm sai làn (ván không kết thúc).
/// Item có cơ chế riêng (thay đổi luật thua), không chỉ khác hệ số điểm.
/// </summary>
public sealed class ShieldTile : Tile
{
    public override string Kind => TileKinds.Shield;
    public override int BasePoints => 2;

    public override void OnHit(IEffectTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.GrantShield();
    }
}

using PianoTiles.Core.Interfaces;

namespace PianoTiles.Core.Entities;

/// <summary>
/// Ô "Chậm": chạm đúng sẽ làm toàn bộ bàn rơi chậm lại trong vài giây (thời lượng và hệ số lấy từ level JSON).
/// Item có cơ chế riêng (thay đổi tốc độ), không chỉ khác hệ số điểm.
/// </summary>
public sealed class SlowTile : Tile
{
    public override string Kind => TileKinds.Slow;
    public override int BasePoints => 2;

    public override void OnHit(IEffectTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.ActivateSlow();
    }
}

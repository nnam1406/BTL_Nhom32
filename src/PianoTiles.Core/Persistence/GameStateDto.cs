using PianoTiles.Core.Entities;

namespace PianoTiles.Core.Persistence;

/// <summary>Ảnh chụp một ô (DTO để tuần tự hoá JSON).</summary>
public sealed class TileDto
{
    public int Lane { get; set; }
    public float Y { get; set; }
    public string Kind { get; set; } = TileKinds.Normal;
    public bool IsHit { get; set; }
    public int Note { get; set; }
}

/// <summary>DTO lưu toàn bộ trạng thái ván chơi (save_slot_N.json).</summary>
public sealed class GameStateDto
{
    public string LevelId { get; set; } = string.Empty;
    public int Score { get; set; }
    public int Combo { get; set; }
    public int TilesHit { get; set; }
    public float Elapsed { get; set; }
    public int SpawnedCount { get; set; }
    public int SpawnPosition { get; set; }
    public float SlowRemaining { get; set; }
    public int ShieldCharges { get; set; }
    public DateTime SavedAt { get; set; }
    public List<TileDto> Tiles { get; set; } = new();
}

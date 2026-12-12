namespace PianoTiles.Core.Persistence;

public sealed class HighScoreEntry
{
    public string Name { get; set; } = "Player";
    public int Score { get; set; }
    public int TilesHit { get; set; }
    public DateTime AchievedAt { get; set; }
}

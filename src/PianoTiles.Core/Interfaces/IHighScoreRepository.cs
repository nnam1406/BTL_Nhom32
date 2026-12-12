using PianoTiles.Core.Persistence;

namespace PianoTiles.Core.Interfaces;

public interface IHighScoreRepository
{
    IReadOnlyList<HighScoreEntry> GetTop(string levelId);

    /// <returns>true nếu điểm lọt vào bảng Top.</returns>
    bool Submit(string levelId, HighScoreEntry entry);
}

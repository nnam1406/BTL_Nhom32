using PianoTiles.Core.Entities;

namespace PianoTiles.Core.Interfaces;

public interface ILevelLoader
{
    /// <exception cref="PianoTiles.Core.Exceptions.InvalidLevelDataException">Dữ liệu màn chơi không hợp lệ.</exception>
    IReadOnlyList<LevelConfig> LoadAll();

    /// <exception cref="PianoTiles.Core.Exceptions.InvalidLevelDataException">Không tìm thấy/không hợp lệ.</exception>
    LevelConfig Load(string levelId);
}

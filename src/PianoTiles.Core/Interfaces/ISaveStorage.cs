using PianoTiles.Core.Persistence;

namespace PianoTiles.Core.Interfaces;

/// <summary>Lưu/tải tiến trình. Đổi JSON ↔ PlayerPrefs không phải sửa Core.</summary>
public interface ISaveStorage
{
    bool Exists(string slot);

    void Save(string slot, GameStateDto state);

    /// <exception cref="PianoTiles.Core.Exceptions.SaveCorruptedException">Tệp lưu hỏng.</exception>
    /// <exception cref="FileNotFoundException">Slot chưa có dữ liệu.</exception>
    GameStateDto Load(string slot);
}

using PianoTiles.Core.Entities;

namespace PianoTiles.Core.Interfaces;

/// <summary>Factory Method + Object Pool cho ô đen.</summary>
public interface ITileFactory
{
    /// <summary>Loại ô này đã được đăng ký chưa (dùng để kiểm tra tệp lưu).</summary>
    bool IsRegistered(string kind);

    /// <exception cref="ArgumentException">Loại ô chưa đăng ký.</exception>
    Tile Create(string kind, int lane, float y, int note);

    void Release(Tile tile);
}

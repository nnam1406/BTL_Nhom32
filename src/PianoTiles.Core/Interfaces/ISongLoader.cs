using PianoTiles.Core.Entities;

namespace PianoTiles.Core.Interfaces;

/// <summary>Nạp bài nhạc/beatmap. Đổi JSON ↔ nguồn khác không phải sửa Core.</summary>
public interface ISongLoader
{
    /// <exception cref="PianoTiles.Core.Exceptions.InvalidSongDataException">Dữ liệu bài nhạc không hợp lệ.</exception>
    IReadOnlyList<Song> LoadAll();

    /// <exception cref="PianoTiles.Core.Exceptions.InvalidSongDataException">Không tìm thấy/không hợp lệ.</exception>
    Song Load(string songId);
}

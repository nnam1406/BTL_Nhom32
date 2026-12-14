using System.Text.Json;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Interfaces;

namespace PianoTiles.Data;

/// <summary>
/// Nạp bài nhạc + beatmap từ thư mục chứa song_*.json. Thêm bài mới chỉ cần thêm một tệp JSON, không biên dịch lại.
/// Mọi lỗi dữ liệu được báo bằng <see cref="InvalidSongDataException"/> kèm đường dẫn tệp.
/// </summary>
public sealed class JsonSongLoader : ISongLoader
{
    private readonly string _directory;

    public JsonSongLoader(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
    }

    public IReadOnlyList<Song> LoadAll()
    {
        if (!Directory.Exists(_directory))
        {
            throw new InvalidSongDataException($"Songs directory not found: {_directory}");
        }

        string[] files = Directory.GetFiles(_directory, "song_*.json");
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        if (files.Length == 0)
        {
            throw new InvalidSongDataException($"No song_*.json files found in: {_directory}");
        }

        var songs = new List<Song>(files.Length);
        foreach (string file in files)
        {
            songs.Add(ReadFile(file));
        }

        return songs;
    }

    public Song Load(string songId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(songId);
        Song? song = LoadAll().FirstOrDefault(s => s.Id == songId);
        return song ?? throw new InvalidSongDataException($"Song '{songId}' was not found.");
    }

    private static Song ReadFile(string path)
    {
        try
        {
            string json = File.ReadAllText(path);
            SongFile file = JsonSerializer.Deserialize<SongFile>(json, JsonDefaults.Options)
                ?? throw new InvalidSongDataException($"Song file is empty: {path}");

            if (string.IsNullOrWhiteSpace(file.SongId))
            {
                throw new InvalidSongDataException($"Song file has no songId: {path}");
            }

            return new Song(file.Name, file.Notes, file.Lanes, file.Beats, file.SongId, file.Chords);
        }
        catch (JsonException ex)
        {
            throw new InvalidSongDataException($"Invalid JSON in '{path}': {ex.Message}", ex);
        }
        catch (IOException ex)
        {
            throw new InvalidSongDataException($"Cannot read song file '{path}': {ex.Message}", ex);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidSongDataException($"Invalid song data in '{path}': {ex.Message}", ex);
        }
    }

    /// <summary>Hình dạng tệp JSON của một bài nhạc (DTO nội bộ của tầng Data).</summary>
    private sealed class SongFile
    {
        public string SongId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Bpm { get; set; }
        public int[] Notes { get; set; } = Array.Empty<int>();
        public int[]? Lanes { get; set; }
        public float[]? Beats { get; set; }

        /// <summary>Hợp âm đệm song song với notes: tên hợp âm tại nốt đổi hợp âm, null tại nốt giữ hợp âm cũ.</summary>
        public string?[]? Chords { get; set; }
    }
}

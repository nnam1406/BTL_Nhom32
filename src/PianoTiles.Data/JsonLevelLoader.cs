using System.Text.Json;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Interfaces;

namespace PianoTiles.Data;

/// <summary>Nạp các màn chơi từ thư mục chứa level_*.json. Thêm màn mới chỉ cần thêm tệp.</summary>
public sealed class JsonLevelLoader : ILevelLoader
{
    private readonly string _directory;

    public JsonLevelLoader(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
    }

    public IReadOnlyList<LevelConfig> LoadAll()
    {
        if (!Directory.Exists(_directory))
        {
            throw new InvalidLevelDataException($"Levels directory not found: {_directory}");
        }

        string[] files = Directory.GetFiles(_directory, "level_*.json");
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        if (files.Length == 0)
        {
            throw new InvalidLevelDataException($"No level_*.json files found in: {_directory}");
        }

        var levels = new List<LevelConfig>(files.Length);
        foreach (string file in files)
        {
            levels.Add(ReadFile(file));
        }

        return levels;
    }

    public LevelConfig Load(string levelId)
    {
        LevelConfig? level = LoadAll().FirstOrDefault(l => l.LevelId == levelId);
        return level ?? throw new InvalidLevelDataException($"Level '{levelId}' was not found.");
    }

    private static LevelConfig ReadFile(string path)
    {
        try
        {
            string json = File.ReadAllText(path);
            LevelConfig level = JsonSerializer.Deserialize<LevelConfig>(json, JsonDefaults.Options)
                ?? throw new InvalidLevelDataException($"Level file is empty: {path}");
            level.Validate();
            return level;
        }
        catch (JsonException ex)
        {
            throw new InvalidLevelDataException($"Invalid JSON in '{path}': {ex.Message}", ex);
        }
        catch (IOException ex)
        {
            throw new InvalidLevelDataException($"Cannot read level file '{path}': {ex.Message}", ex);
        }
    }
}

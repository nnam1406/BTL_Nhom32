using System.Text.Json;
using System.Text.RegularExpressions;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Persistence;

namespace PianoTiles.Data;

/// <summary>Lưu/tải GameStateDto dưới dạng save_{slot}.json. Ghi qua tệp tạm để không hỏng save cũ khi lỗi.</summary>
public sealed class JsonSaveStorage : ISaveStorage
{
    private static readonly Regex SlotPattern = new("^[A-Za-z0-9_-]+$", RegexOptions.Compiled);

    private readonly string _directory;

    public JsonSaveStorage(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
    }

    public bool Exists(string slot) => File.Exists(PathFor(slot));

    public void Save(string slot, GameStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        string path = PathFor(slot);
        Directory.CreateDirectory(_directory);

        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(state, JsonDefaults.Options));
        File.Move(temp, path, overwrite: true);
    }

    public GameStateDto Load(string slot)
    {
        string path = PathFor(slot);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Save slot '{slot}' does not exist.", path);
        }

        try
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<GameStateDto>(json, JsonDefaults.Options)
                ?? throw new SaveCorruptedException($"Save slot '{slot}' is empty.");
        }
        catch (JsonException ex)
        {
            throw new SaveCorruptedException($"Save slot '{slot}' is corrupted: {ex.Message}", ex);
        }
    }

    private string PathFor(string slot)
    {
        if (string.IsNullOrWhiteSpace(slot) || !SlotPattern.IsMatch(slot))
        {
            throw new ArgumentException("Slot may only contain letters, digits, '_' and '-'.", nameof(slot));
        }

        return Path.Combine(_directory, $"save_{slot}.json");
    }
}

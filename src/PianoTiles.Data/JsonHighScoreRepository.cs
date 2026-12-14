using System.Text.Json;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Persistence;

namespace PianoTiles.Data;

/// <summary>
/// Bảng điểm cao bền vững (highscore.json). Tệp hỏng không làm văng game:
/// tệp được đổi tên thành .corrupt rồi bắt đầu bảng mới.
/// </summary>
public sealed class JsonHighScoreRepository : IHighScoreRepository
{
    private readonly string _path;
    private Dictionary<string, HighScoreTable>? _tables;

    public JsonHighScoreRepository(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    public IReadOnlyList<HighScoreEntry> GetTop(string levelId)
    {
        Dictionary<string, HighScoreTable> tables = EnsureLoaded();
        return tables.TryGetValue(levelId, out HighScoreTable? table)
            ? table.Entries
            : Array.Empty<HighScoreEntry>();
    }

    public bool Submit(string levelId, HighScoreEntry entry)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(levelId);
        ArgumentNullException.ThrowIfNull(entry);

        Dictionary<string, HighScoreTable> tables = EnsureLoaded();
        if (!tables.TryGetValue(levelId, out HighScoreTable? table))
        {
            table = new HighScoreTable();
            tables[levelId] = table;
        }

        bool accepted = table.TryAdd(entry);
        if (accepted)
        {
            Persist(tables);
        }

        return accepted;
    }

    private Dictionary<string, HighScoreTable> EnsureLoaded()
    {
        if (_tables != null)
        {
            return _tables;
        }

        _tables = new Dictionary<string, HighScoreTable>();
        if (!File.Exists(_path))
        {
            return _tables;
        }

        try
        {
            string json = File.ReadAllText(_path);
            var raw = JsonSerializer.Deserialize<Dictionary<string, List<HighScoreEntry>>>(json, JsonDefaults.Options);
            if (raw != null)
            {
                foreach (KeyValuePair<string, List<HighScoreEntry>> pair in raw)
                {
                    _tables[pair.Key] = new HighScoreTable(pair.Value);
                }
            }
        }
        catch (JsonException)
        {
            // Tệp hỏng: giữ lại bản sao để điều tra, rồi bắt đầu bảng điểm mới (hành vi định nghĩa rõ, không nuốt lỗi).
            File.Move(_path, _path + ".corrupt", overwrite: true);
            _tables = new Dictionary<string, HighScoreTable>();
        }

        return _tables;
    }

    private void Persist(Dictionary<string, HighScoreTable> tables)
    {
        var raw = new Dictionary<string, List<HighScoreEntry>>();
        foreach (KeyValuePair<string, HighScoreTable> pair in tables)
        {
            raw[pair.Key] = pair.Value.Entries.ToList();
        }

        string? directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_path, JsonSerializer.Serialize(raw, JsonDefaults.Options));
    }
}

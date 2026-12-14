using System.Text.Json;

namespace PianoTiles.Data;

/// <summary>Đọc/ghi config.json. Thiếu hoặc hỏng tệp → dùng cấu hình mặc định.</summary>
public sealed class JsonConfigStore
{
    private readonly string _path;

    public JsonConfigStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    public AppConfig Load()
    {
        if (!File.Exists(_path))
        {
            return new AppConfig();
        }

        try
        {
            string json = File.ReadAllText(_path);
            AppConfig config = JsonSerializer.Deserialize<AppConfig>(json, JsonDefaults.Options) ?? new AppConfig();
            config.Normalize();
            return config;
        }
        catch (JsonException)
        {
            // Hành vi định nghĩa rõ: config hỏng → mặc định (người dùng có thể lưu đè từ màn Cài đặt).
            return new AppConfig();
        }
    }

    public void Save(AppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        config.Normalize();

        string? directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_path, JsonSerializer.Serialize(config, JsonDefaults.Options));
    }
}

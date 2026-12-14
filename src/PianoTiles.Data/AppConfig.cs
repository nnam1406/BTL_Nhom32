namespace PianoTiles.Data;

/// <summary>Cấu hình ứng dụng đọc từ Assets/config.json (không hard-code phím/đường dẫn trong mã).</summary>
public sealed class AppConfig
{
    public string PlayerName { get; set; } = "Player";

    /// <summary>Bật/tắt hiệu ứng âm thanh (SFX: nốt, thắng, thua, item).</summary>
    public bool SoundEnabled { get; set; } = true;

    /// <summary>Bật/tắt nhạc nền (BGM).</summary>
    public bool MusicEnabled { get; set; } = true;

    /// <summary>Âm lượng 0..1.</summary>
    public float Volume { get; set; } = 0.6f;

    /// <summary>Tên phím (System.Windows.Forms.Keys) cho 4 làn, từ trái sang phải.</summary>
    public string[] LaneKeys { get; set; } = { "D", "F", "J", "K" };

    public string PauseKey { get; set; } = "Escape";

    /// <summary>Đường dẫn tương đối so với thư mục chạy chương trình.</summary>
    public string LevelsDirectory { get; set; } = "Assets/levels";

    public string SongsDirectory { get; set; } = "Assets/songs";

    public string SavesDirectory { get; set; } = "saves";
    public string HighScorePath { get; set; } = "highscore.json";

    /// <summary>Đưa các giá trị sai về mặc định hợp lệ (không để config hỏng làm văng game).</summary>
    public void Normalize()
    {
        Volume = Math.Clamp(Volume, 0f, 1f);
        if (string.IsNullOrWhiteSpace(PlayerName))
        {
            PlayerName = "Player";
        }

        if (LaneKeys == null || LaneKeys.Length != 4)
        {
            LaneKeys = new[] { "D", "F", "J", "K" };
        }

        if (string.IsNullOrWhiteSpace(SongsDirectory))
        {
            SongsDirectory = "Assets/songs";
        }

        if (string.IsNullOrWhiteSpace(PauseKey))
        {
            PauseKey = "Escape";
        }
    }
}

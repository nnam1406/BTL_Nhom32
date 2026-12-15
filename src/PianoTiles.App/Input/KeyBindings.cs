using PianoTiles.Data;

namespace PianoTiles.App.Input;

/// <summary>Chuyển tên phím trong config.json thành <see cref="Keys"/>; tên sai → dùng phím mặc định.</summary>
internal static class KeyBindings
{
    private static readonly Keys[] DefaultLaneKeys = { Keys.D, Keys.F, Keys.J, Keys.K };

    public static Keys[] LaneKeys(AppConfig config)
    {
        var keys = new Keys[DefaultLaneKeys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            string? name = i < config.LaneKeys.Length ? config.LaneKeys[i] : null;
            keys[i] = Enum.TryParse(name, ignoreCase: true, out Keys parsed) ? parsed : DefaultLaneKeys[i];
        }

        return keys;
    }

    public static Keys PauseKey(AppConfig config) =>
        Enum.TryParse(config.PauseKey, ignoreCase: true, out Keys parsed) ? parsed : Keys.Escape;
}

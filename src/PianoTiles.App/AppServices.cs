using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Rules;
using PianoTiles.Data;
using PianoTiles.App.Audio;

namespace PianoTiles.App;

/// <summary>Các dịch vụ dùng chung (tiêm phụ thuộc qua constructor, không dùng Singleton).</summary>
internal sealed class AppServices : IDisposable
{
    private readonly JsonConfigStore _configStore;

    private AppServices(
        AppConfig config,
        JsonConfigStore configStore,
        ILevelLoader levels,
        ISongLoader songs,
        ISaveStorage saves,
        IHighScoreRepository highScores,
        AudioManager audio)
    {
        Config = config;
        _configStore = configStore;
        Levels = levels;
        Songs = songs;
        Saves = saves;
        HighScores = highScores;
        Audio = audio;
    }

    public AppConfig Config { get; }
    public ILevelLoader Levels { get; }
    public ISongLoader Songs { get; }
    public ISaveStorage Saves { get; }
    public IHighScoreRepository HighScores { get; }
    public AudioManager Audio { get; }

    public static AppServices Create(string baseDirectory)
    {
        var configStore = new JsonConfigStore(Path.Combine(baseDirectory, "Assets", "config.json"));
        AppConfig config = configStore.Load();

        string Resolve(string path) => Path.IsPathRooted(path) ? path : Path.Combine(baseDirectory, path);

        var audio = new AudioManager
        {
            Enabled = config.SoundEnabled,
            MusicEnabled = config.MusicEnabled,
            Volume = config.Volume
        };
        return new AppServices(
            config,
            configStore,
            new JsonLevelLoader(Resolve(config.LevelsDirectory)),
            new JsonSongLoader(Resolve(config.SongsDirectory)),
            new JsonSaveStorage(Resolve(config.SavesDirectory)),
            new JsonHighScoreRepository(Resolve(config.HighScorePath)),
            audio);
    }

    /// <summary>Điểm lắp ráp một ván chơi: nạp bài nhạc của màn (nếu có) rồi tiêm vào <see cref="GameSession"/>.</summary>
    /// <exception cref="PianoTiles.Core.Exceptions.InvalidSongDataException">Bài nhạc của màn không hợp lệ.</exception>
    public GameSession CreateSession(LevelConfig level)
    {
        Song? song = string.IsNullOrWhiteSpace(level.SongId) ? null : Songs.Load(level.SongId);
        return new GameSession(level, spawnStrategy: null, factory: null, song);
    }

    /// <summary>Ghi config hiện tại ra đĩa và áp dụng cho âm thanh.</summary>
    public void SaveConfig()
    {
        Audio.Enabled = Config.SoundEnabled;
        Audio.MusicEnabled = Config.MusicEnabled;
        Audio.Volume = Config.Volume;
        _configStore.Save(Config);
    }

    public void Dispose() => Audio.Dispose();
}

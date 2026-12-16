using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Rules;
using PianoTiles.Data;
using Xunit;

namespace PianoTiles.Core.Tests;

/// <summary>
/// Kiểm thử tích hợp trên dữ liệu thật của game (Assets/levels, Assets/songs) và trên thư mục tạm:
/// nạp bài nhạc, toàn vẹn tham chiếu level → bài nhạc, mọi màn đều khả thắng, báo lỗi dữ liệu hỏng.
/// </summary>
public class ShippedContentTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pt_content_" + Guid.NewGuid().ToString("N"));

    public ShippedContentTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    private static string AssetFolder(string name) => Path.Combine(AppContext.BaseDirectory, "Assets", name);

    private string WriteSong(string fileName, string json)
    {
        string path = Path.Combine(_dir, fileName);
        File.WriteAllText(path, json);
        return path;
    }

    [Fact]
    [Trait("TC", "TC-62")]
    public void ShippedSongs_AreValidBeatmaps()
    {
        IReadOnlyList<Song> songs = new JsonSongLoader(AssetFolder("songs")).LoadAll();

        Assert.True(songs.Count >= 4, "Cần ít nhất 4 bản nhạc (checklist 1.1, nhánh Rhythm).");
        Assert.All(songs, s => Assert.True(s.HasBeatmap, $"Bài '{s.Id}' thiếu beatmap."));
        Assert.Equal(songs.Count, songs.Select(s => s.Id).Distinct().Count());
        Assert.All(songs, s => Assert.True(s.Notes.Count >= 20, $"Bài '{s.Id}' quá ngắn."));
    }

    [Fact]
    [Trait("TC", "TC-63")]
    public void ShippedLevels_ReferenceExistingSongs_AndTuningIsValid()
    {
        IReadOnlyList<LevelConfig> levels = new JsonLevelLoader(AssetFolder("levels")).LoadAll();
        var songIds = new JsonSongLoader(AssetFolder("songs")).LoadAll().Select(s => s.Id).ToHashSet();

        Assert.True(levels.Count >= 6);
        foreach (LevelConfig level in levels.Where(l => !string.IsNullOrWhiteSpace(l.SongId)))
        {
            Assert.Contains(level.SongId!, songIds);
        }

        Assert.True(levels.Select(l => l.SongId).Where(id => id != null).Distinct().Count() >= 4,
            "Các màn phải dùng ít nhất 4 bài nhạc khác nhau, không chỉ đổi thông số.");
        Assert.Contains(levels, l => l.SlowChance > 0d);
        Assert.Contains(levels, l => l.ShieldChance > 0d);
    }

    [Fact]
    [Trait("TC", "TC-83")]
    public void ShippedSongs_AccompanimentFitsTheMelody()
    {
        // Phần đệm viết sẵn phải hợp giọng với giai điệu: phần lớn độ dài giai điệu là nốt thuộc hợp âm đệm
        // (chống tái phát BUG-05: bài bị viết lệch giọng so với hợp âm).
        foreach (Song song in new JsonSongLoader(AssetFolder("songs")).LoadAll())
        {
            Assert.True(song.HasChords, $"Bài '{song.Id}' thiếu phần đệm (chords).");
            var harmony = new SongHarmony(song);
            Assert.True(harmony.IsWrittenInSong);
            float ratio = harmony.ChordToneRatio();
            Assert.True(ratio >= 0.7f, $"Bài '{song.Id}': chỉ {ratio:P0} giai điệu thuộc hợp âm đệm.");
        }
    }

    [Fact]
    [Trait("TC", "TC-84")]
    public void ShippedClassicLevels_EndExactlyAtTheEndOfTheSong()
    {
        IReadOnlyList<LevelConfig> levels = new JsonLevelLoader(AssetFolder("levels")).LoadAll();
        var songLoader = new JsonSongLoader(AssetFolder("songs"));

        foreach (LevelConfig level in levels.Where(l => l.Mode == GameMode.Classic && !string.IsNullOrWhiteSpace(l.SongId)))
        {
            int notes = songLoader.Load(level.SongId!).Notes.Count;
            Assert.True(level.TotalTiles % notes == 0,
                $"{level.LevelId}: {level.TotalTiles} ô không phải bội số {notes} nốt của bài → ván kết thúc giữa câu nhạc.");
        }
    }

    [Fact]
    [Trait("TC", "TC-64")]
    public void ShippedLevels_AreWinnableOrSurvivableWithPerfectPlay()
    {
        IReadOnlyList<LevelConfig> levels = new JsonLevelLoader(AssetFolder("levels")).LoadAll();
        var songLoader = new JsonSongLoader(AssetFolder("songs"));

        foreach (LevelConfig level in levels)
        {
            Song? song = string.IsNullOrWhiteSpace(level.SongId) ? null : songLoader.Load(level.SongId);
            var session = new GameSession(level, spawnStrategy: null, factory: null, song);
            session.Start();

            switch (level.Mode)
            {
                case GameMode.Classic:
                    SessionDriver.PlayPerfectly(session);
                    Assert.True(GameState.Win == session.State, $"{level.LevelId} phải khả thắng.");
                    Assert.Equal(level.TotalTiles, session.TilesHit);
                    Assert.Equal(GameEndReason.Completed, session.EndReason);
                    break;
                case GameMode.Zen:
                    SessionDriver.PlayPerfectly(session);
                    Assert.True(GameState.Win == session.State, $"{level.LevelId} phải kết thúc bằng hết giờ.");
                    Assert.Equal(GameEndReason.TimeUp, session.EndReason);
                    break;
                default: // Arcade: không có điều kiện thắng, chỉ cần chơi hoàn hảo mà không bị thua
                    SessionDriver.PlayPerfectly(session, maxSteps: 5_000);
                    Assert.True(GameState.Playing == session.State, $"{level.LevelId} không được bế tắc/tự thua.");
                    Assert.True(session.TilesHit > 50);
                    break;
            }
        }
    }

    [Fact]
    [Trait("TC", "TC-65")]
    public void JsonSongLoader_ReadsValidFile_AndFindsSongById()
    {
        WriteSong("song_a.json", """{ "songId": "a", "name": "A", "notes": [0, 2], "lanes": [1, 3], "beats": [1, 2] }""");

        var loader = new JsonSongLoader(_dir);
        Song song = Assert.Single(loader.LoadAll());

        Assert.Equal("a", song.Id);
        Assert.Equal(3, song.LaneAt(1));
        Assert.Equal(2f, song.BeatsAt(1));
        Assert.Equal("A", loader.Load("a").Name);
        Assert.Throws<InvalidSongDataException>(() => loader.Load("missing"));
    }

    [Fact]
    [Trait("TC", "TC-66")]
    public void JsonSongLoader_RejectsBrokenFilesWithClearErrors()
    {
        var loader = new JsonSongLoader(_dir);
        Assert.Throws<InvalidSongDataException>(() => loader.LoadAll()); // thư mục trống

        string[] broken =
        {
            "{ not json",                                                                            // JSON hỏng
            """{ "songId": "", "name": "x", "notes": [0] }""",                                       // thiếu songId
            """{ "songId": "b", "name": "x", "notes": [0, 1], "lanes": [0] }""",                    // lệch độ dài
            """{ "songId": "b", "name": "x", "notes": [0], "lanes": [9] }""",                       // làn ngoài [0,3]
            """{ "songId": "b", "name": "x", "notes": [0], "lanes": [0], "beats": [0.5] }""",       // < 1 phách
            """{ "songId": "b", "name": "x", "notes": [] }""",                                       // không có nốt
            """{ "songId": "b", "name": "x", "notes": [0, 2], "chords": ["C"] }""",                 // đệm lệch độ dài
            """{ "songId": "b", "name": "x", "notes": [0, 2], "chords": ["H", null] }""",           // tên hợp âm sai
            """{ "songId": "b", "name": "x", "notes": [0, 2], "chords": [null, "C"] }"""            // nốt đầu không có hợp âm
        };

        foreach (string json in broken)
        {
            string path = WriteSong("song_bad.json", json);
            Assert.Throws<InvalidSongDataException>(() => loader.LoadAll());
            File.Delete(path);
        }

        Assert.Throws<InvalidSongDataException>(() => new JsonSongLoader(Path.Combine(_dir, "missing")).LoadAll());
    }

    [Fact]
    [Trait("TC", "TC-67")]
    public void FakeSaveStorage_RoundTripsASessionThroughTheInterface()
    {
        var storage = new InMemorySaveStorage();
        GameSession original = SessionDriver.Started(TestLevels.Classic(total: 30), 0, 1, 2, 3);
        SessionDriver.TapTarget(original);
        SessionDriver.TapTarget(original);

        storage.Save("1", original.CreateSnapshot());
        var restored = new GameSession(TestLevels.Classic(total: 30), new FixedLaneStrategy(0, 1, 2, 3));
        restored.Restore(storage.Load("1"));

        Assert.True(storage.Exists("1"));
        Assert.Equal(1, storage.SaveCalls);
        Assert.Equal(original.Score, restored.Score);
        Assert.Equal(original.TilesHit, restored.TilesHit);
        Assert.Throws<FileNotFoundException>(() => storage.Load("2"));
    }
}

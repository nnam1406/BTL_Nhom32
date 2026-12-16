using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Persistence;
using PianoTiles.Core.Rules;
using PianoTiles.Data;
using Xunit;

namespace PianoTiles.Core.Tests;

/// <summary>Kiểm thử tích hợp: Core + Data (Save/Load, level JSON, điểm cao) trên thư mục tạm.</summary>
public class SaveLoadTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pt_tests_" + Guid.NewGuid().ToString("N"));

    public SaveLoadTests()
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

    private static GameSession PlayedSession()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(total: 30), 0, 1, 2, 3);
        for (int i = 0; i < 4; i++)
        {
            SessionDriver.TapTarget(session);
        }

        for (int i = 0; i < 5; i++)
        {
            session.Update(SessionDriver.Dt);
        }

        return session;
    }

    [Fact]
    [Trait("TC", "TC-32")]
    public void Snapshot_Restore_RoundTripsAllState()
    {
        GameSession original = PlayedSession();
        GameStateDto snapshot = original.CreateSnapshot();

        var restored = new GameSession(TestLevels.Classic(total: 30), new FixedLaneStrategy(0, 1, 2, 3));
        restored.Restore(snapshot);

        Assert.Equal(GameState.Paused, restored.State);
        Assert.Equal(original.Score, restored.Score);
        Assert.Equal(original.Combo, restored.Combo);
        Assert.Equal(original.TilesHit, restored.TilesHit);
        Assert.Equal(original.Elapsed, restored.Elapsed);
        Assert.Equal(original.Spawner.SpawnedCount, restored.Spawner.SpawnedCount);

        var a = original.Board.ActiveTiles.OrderByDescending(t => t.Y).ToList();
        var b = restored.Board.ActiveTiles.OrderByDescending(t => t.Y).ToList();
        Assert.Equal(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++)
        {
            Assert.Equal(a[i].Lane, b[i].Lane);
            Assert.Equal(a[i].Y, b[i].Y);
            Assert.Equal(a[i].IsHit, b[i].IsHit);
        }

        restored.Resume();
        restored.Update(SessionDriver.Dt);
        Assert.Equal(GameState.Playing, restored.State);
    }

    [Fact]
    [Trait("TC", "TC-33")]
    public void Restore_RejectsOtherLevelAndInvalidData()
    {
        GameStateDto snapshot = PlayedSession().CreateSnapshot();
        var session = new GameSession(TestLevels.Classic(total: 30), new FixedLaneStrategy());

        Assert.Throws<SaveCorruptedException>(() => session.Restore(new GameStateDto { LevelId = "OTHER" }));

        snapshot.Tiles[0].Lane = 9;
        Assert.Throws<SaveCorruptedException>(() => session.Restore(snapshot));

        GameStateDto negative = PlayedSession().CreateSnapshot();
        negative.Score = -5;
        Assert.Throws<SaveCorruptedException>(() => session.Restore(negative));
    }

    [Fact]
    [Trait("TC", "TC-34")]
    public void JsonSaveStorage_SavesAndLoadsSnapshot()
    {
        var storage = new JsonSaveStorage(Path.Combine(_dir, "saves"));
        GameSession original = PlayedSession();

        storage.Save("1", original.CreateSnapshot());
        Assert.True(storage.Exists("1"));
        GameStateDto loaded = storage.Load("1");

        var restored = new GameSession(TestLevels.Classic(total: 30), new FixedLaneStrategy(0, 1, 2, 3));
        restored.Restore(loaded);
        Assert.Equal(original.Score, restored.Score);
        Assert.Equal(original.TilesHit, restored.TilesHit);
    }

    [Fact]
    [Trait("TC", "TC-35")]
    public void JsonSaveStorage_CorruptedOrMissingFile_ThrowsClearErrors()
    {
        string folder = Path.Combine(_dir, "saves");
        Directory.CreateDirectory(folder);
        var storage = new JsonSaveStorage(folder);

        Assert.False(storage.Exists("1"));
        Assert.Throws<FileNotFoundException>(() => storage.Load("1"));

        File.WriteAllText(Path.Combine(folder, "save_1.json"), "{ this is not json");
        Assert.Throws<SaveCorruptedException>(() => storage.Load("1"));

        Assert.Throws<ArgumentException>(() => storage.Exists("../evil"));
    }

    [Fact]
    [Trait("TC", "TC-36")]
    public void JsonLevelLoader_ReadsValidFileAndRejectsInvalidOnes()
    {
        string folder = Path.Combine(_dir, "levels");
        Directory.CreateDirectory(folder);
        File.WriteAllText(
            Path.Combine(folder, "level_01.json"),
            """{ "levelId": "A", "name": "A", "mode": "Zen", "timeLimitSeconds": 20, "baseSpeed": 3, "maxSpeed": 6 }""");

        var loader = new JsonLevelLoader(folder);
        LevelConfig level = Assert.Single(loader.LoadAll());
        Assert.Equal(GameMode.Zen, level.Mode);
        Assert.Equal("A", loader.Load("A").LevelId);
        Assert.Throws<InvalidLevelDataException>(() => loader.Load("missing"));

        File.WriteAllText(Path.Combine(folder, "level_02.json"), """{ "levelId": "B", "baseSpeed": 0 }""");
        Assert.Throws<InvalidLevelDataException>(() => loader.LoadAll());

        File.WriteAllText(Path.Combine(folder, "level_02.json"), "not json at all");
        Assert.Throws<InvalidLevelDataException>(() => loader.LoadAll());
    }

    [Fact]
    [Trait("TC", "TC-37")]
    public void ShippedLevelFiles_AreValidAndCoverAllModes()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Assets", "levels");
        IReadOnlyList<LevelConfig> levels = new JsonLevelLoader(folder).LoadAll();

        Assert.True(levels.Count >= 5, "Cần ít nhất 5 màn chơi (A1.2).");
        Assert.Contains(levels, l => l.Mode == GameMode.Classic);
        Assert.Contains(levels, l => l.Mode == GameMode.Arcade);
        Assert.Contains(levels, l => l.Mode == GameMode.Zen);
        Assert.Equal(levels.Count, levels.Select(l => l.LevelId).Distinct().Count());
    }

    [Fact]
    [Trait("TC", "TC-38")]
    public void JsonHighScoreRepository_PersistsAndSurvivesCorruption()
    {
        string path = Path.Combine(_dir, "highscore.json");
        var repository = new JsonHighScoreRepository(path);

        Assert.Empty(repository.GetTop("LV01"));
        Assert.True(repository.Submit("LV01", new HighScoreEntry { Name = "An", Score = 50, AchievedAt = DateTime.UtcNow }));

        var reopened = new JsonHighScoreRepository(path);
        Assert.Equal("An", Assert.Single(reopened.GetTop("LV01")).Name);

        File.WriteAllText(path, "{ broken");
        var afterCorruption = new JsonHighScoreRepository(path);
        Assert.Empty(afterCorruption.GetTop("LV01"));
        Assert.True(File.Exists(path + ".corrupt"));
    }
}

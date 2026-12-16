using PianoTiles.Core.AI;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Patterns;
using PianoTiles.Core.Rules;
using Xunit;

namespace PianoTiles.Core.Tests;

/// <summary>Kiểm thử bài nhạc/beatmap, thuật toán đồng bộ nhịp TT5 và việc chọn loại ô theo xác suất.</summary>
public class BeatmapTests
{
    [Fact]
    [Trait("TC", "TC-52")]
    public void Song_RejectsInvalidBeatmapData()
    {
        int[] notes = { 0, 1, 2 };

        Assert.Throws<ArgumentException>(() => new Song("s", Array.Empty<int>()));
        Assert.Throws<ArgumentException>(() => new Song(" ", notes));
        Assert.Throws<ArgumentException>(() => new Song("s", notes, lanes: new[] { 0, 1 }));          // lệch độ dài
        Assert.Throws<ArgumentException>(() => new Song("s", notes, lanes: new[] { 0, 1, 4 }));       // làn ngoài [0,3]
        Assert.Throws<ArgumentException>(() => new Song("s", notes, lanes: new[] { 0, 1, -1 }));
        Assert.Throws<ArgumentException>(() => new Song("s", notes, beats: new[] { 1f, 1f }));        // lệch độ dài
        Assert.Throws<ArgumentException>(() => new Song("s", notes, beats: new[] { 1f, 0.5f, 1f }));  // < 1 phách: ô chồng nhau
        Assert.Throws<ArgumentException>(() => new Song("s", notes, beats: new[] { 1f, float.NaN, 1f }));
    }

    [Fact]
    [Trait("TC", "TC-53")]
    public void Song_WrapsAroundAndDefaultsToOneBeat()
    {
        var withMap = new Song("s", new[] { 10, 20, 30 }, new[] { 0, 1, 2 }, id: "s1");

        Assert.True(withMap.HasBeatmap);
        Assert.Equal("s1", withMap.Id);
        Assert.Equal(10, withMap.NoteAt(3));
        Assert.Equal(30, withMap.NoteAt(-1));
        Assert.Equal(1, withMap.LaneAt(4));
        Assert.Equal(1f, withMap.BeatsAt(0));

        var withoutMap = new Song("t", new[] { 1 });
        Assert.False(withoutMap.HasBeatmap);
        Assert.Throws<InvalidOperationException>(() => withoutMap.LaneAt(0));
    }

    [Fact]
    [Trait("TC", "TC-54")]
    public void BeatmapStrategy_UsesSongLanesAndPreviousNoteLengthAsGap()
    {
        var song = new Song("s", new[] { 0, 0, 0 }, new[] { 2, 0, 3 }, new[] { 2f, 1f, 4f });
        var strategy = new BeatmapSpawnStrategy(song, new TileKindPicker(new Random(1), 0d, 0d, 0d));

        Assert.Equal(1f, strategy.NextGap);   // ô đầu: mặc định 1 ô
        SpawnInfo first = strategy.Next();
        Assert.Equal(2, first.Lane);
        Assert.Equal(TileKinds.Normal, first.Kind);

        Assert.Equal(2f, strategy.NextGap);   // độ dài nốt 0
        Assert.Equal(0, strategy.Next().Lane);
        Assert.Equal(1f, strategy.NextGap);   // độ dài nốt 1
        Assert.Equal(3, strategy.Next().Lane);
        Assert.Equal(4f, strategy.NextGap);   // độ dài nốt 2
        Assert.Equal(2, strategy.Next().Lane); // hết bài → lặp vòng
        Assert.Equal(4, strategy.Position);
    }

    [Fact]
    [Trait("TC", "TC-55")]
    public void BeatmapStrategy_SeekRestoresGapAndRejectsBadInput()
    {
        var song = new Song("s", new[] { 0, 0, 0 }, new[] { 2, 0, 3 }, new[] { 2f, 1f, 4f });
        var strategy = new BeatmapSpawnStrategy(song, new TileKindPicker(new Random(1), 0d, 0d, 0d));

        strategy.Seek(2);

        Assert.Equal(1f, strategy.NextGap);
        Assert.Equal(3, strategy.Next().Lane);
        Assert.Throws<ArgumentOutOfRangeException>(() => strategy.Seek(-1));

        var noMap = new Song("n", new[] { 1 });
        Assert.Throws<ArgumentException>(() => new BeatmapSpawnStrategy(noMap, new TileKindPicker(new Random(1), 0d, 0d, 0d)));
    }

    [Fact]
    [Trait("TC", "TC-56")]
    public void Spawner_WithBeatmap_SpacesTilesByNoteLength()
    {
        var song = new Song("s", new[] { 0, 0, 0, 0 }, new[] { 0, 1, 2, 3 }, new[] { 2f, 1f, 3f, 1f });
        var strategy = new BeatmapSpawnStrategy(song, new TileKindPicker(new Random(1), 0d, 0d, 0d));
        var spawner = new TileSpawner(strategy, new TileFactory(), song, totalTiles: 4);
        var board = new Board();

        spawner.TopUp(board);
        Assert.Equal(new[] { 1f, -1f }, board.ActiveTiles.Select(t => t.Y).OrderByDescending(y => y).ToArray()); // cách 2

        board.Advance(1f, 1f);
        spawner.TopUp(board);
        Assert.Equal(new[] { 2f, 0f, -1f }, board.ActiveTiles.Select(t => t.Y).OrderByDescending(y => y).ToArray()); // cách 1
    }

    [Fact]
    [Trait("TC", "TC-57")]
    public void SpawnStrategyFactory_ChoosesStrategyFromLevelData()
    {
        var mapped = new Song("s", new[] { 0 }, new[] { 1 }, id: "s1");
        LevelConfig bySong = new() { LevelId = "A", TotalTiles = 3, SongId = "s1" };
        LevelConfig withPattern = new() { LevelId = "B", TotalTiles = 3, SongId = "s1", SpawnPattern = new[] { 0, 1 } };
        LevelConfig noSong = new() { LevelId = "C", TotalTiles = 3 };

        Assert.IsType<BeatmapSpawnStrategy>(SpawnStrategyFactory.Create(bySong, mapped));
        Assert.IsType<RandomSpawnStrategy>(SpawnStrategyFactory.Create(bySong, Song.Twinkle)); // bài không có beatmap
        Assert.IsType<PatternSpawnStrategy>(SpawnStrategyFactory.Create(withPattern, mapped));
        Assert.IsType<RandomSpawnStrategy>(SpawnStrategyFactory.Create(noSong, mapped));
    }

    [Fact]
    [Trait("TC", "TC-58")]
    public void Session_WithBeatmapSong_PlaysNotesOnTheSongLanes()
    {
        var song = new Song("s", new[] { 0, 2, 4, 5 }, new[] { 3, 2, 1, 0 }, id: "s1");
        var level = new LevelConfig { LevelId = "BM", Mode = GameMode.Classic, TotalTiles = 4, SongId = "s1" };
        var session = new GameSession(level, spawnStrategy: null, factory: null, song);
        var lanes = new List<int>();
        var notes = new List<int>();
        session.OnTileHit += (tile, _) =>
        {
            lanes.Add(tile.Lane);
            notes.Add(tile.Note);
        };

        session.Start();
        SessionDriver.PlayPerfectly(session);

        Assert.Equal(GameState.Win, session.State);
        Assert.Equal(new[] { 3, 2, 1, 0 }, lanes);
        Assert.Equal(new[] { 0, 2, 4, 5 }, notes);
    }

    [Fact]
    [Trait("TC", "TC-59")]
    public void TileKindPicker_FollowsConfiguredChances()
    {
        Assert.Equal(TileKinds.Golden, new TileKindPicker(new Random(5), 1d, 0d, 0d).Pick());
        Assert.Equal(TileKinds.Normal, new TileKindPicker(new Random(5), 0d, 0d, 0d).Pick());

        var picker = new TileKindPicker(new Random(2024), 0.3d, 0.2d, 0.1d);
        var counts = new Dictionary<string, int>();
        const int draws = 20_000;
        for (int i = 0; i < draws; i++)
        {
            string kind = picker.Pick();
            counts[kind] = counts.GetValueOrDefault(kind) + 1;
        }

        Assert.InRange(counts[TileKinds.Golden] / (double)draws, 0.26d, 0.34d);
        Assert.InRange(counts[TileKinds.Slow] / (double)draws, 0.16d, 0.24d);
        Assert.InRange(counts[TileKinds.Shield] / (double)draws, 0.06d, 0.14d);
        Assert.InRange(counts[TileKinds.Normal] / (double)draws, 0.36d, 0.44d);
    }

    [Fact]
    [Trait("TC", "TC-60")]
    public void TileKindPicker_SupportsExtraKindsFromData()
    {
        var extras = new Dictionary<string, double> { ["bomb"] = 1d };
        Assert.Equal("bomb", new TileKindPicker(new Random(3), 0d, 0d, 0d, extras).Pick());

        var split = new TileKindPicker(new Random(9), 0d, 0d, 0d, new Dictionary<string, double> { ["a"] = 0.5d, ["b"] = 0.5d });
        var seen = Enumerable.Range(0, 200).Select(_ => split.Pick()).Distinct().OrderBy(k => k).ToArray();
        Assert.Equal(new[] { "a", "b" }, seen);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new TileKindPicker(new Random(1), 0.5d, 0d, 0d, new Dictionary<string, double> { ["x"] = 0.6d }));
        Assert.Throws<ArgumentException>(() =>
            new TileKindPicker(new Random(1), 0d, 0d, 0d, new Dictionary<string, double> { [" "] = 0.1d }));
    }

    [Fact]
    [Trait("TC", "TC-61")]
    public void TileKindPicker_IsDeterministicForTheSameSeedAndRejectsBadChances()
    {
        var a = new TileKindPicker(new Random(7), 0.3d, 0.3d, 0.3d);
        var b = new TileKindPicker(new Random(7), 0.3d, 0.3d, 0.3d);
        for (int i = 0; i < 100; i++)
        {
            Assert.Equal(a.Pick(), b.Pick());
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => new TileKindPicker(new Random(1), 0.6d, 0.3d, 0.2d)); // tổng > 1
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileKindPicker(new Random(1), -0.1d, 0d, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileKindPicker(new Random(1), double.NaN, 0d, 0d));
    }
}

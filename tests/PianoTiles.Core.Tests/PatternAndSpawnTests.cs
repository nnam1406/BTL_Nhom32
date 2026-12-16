using PianoTiles.Core.AI;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Patterns;
using PianoTiles.Core.Persistence;
using Xunit;

namespace PianoTiles.Core.Tests;

public class PatternAndSpawnTests
{
    [Fact]
    [Trait("TC", "TC-24")]
    public void RandomStrategy_StaysInRangeAndLimitsSameLaneRuns()
    {
        var strategy = new RandomSpawnStrategy(seed: 42, goldenChance: 0.2, maxSameLaneRun: 2);
        int run = 0;
        int last = -1;

        for (int i = 0; i < 2000; i++)
        {
            SpawnInfoCheck(strategy.Next(), ref run, ref last);
        }

        Assert.Equal(2000, strategy.Position);
    }

    private static void SpawnInfoCheck(SpawnInfo info, ref int run, ref int last)
    {
        Assert.InRange(info.Lane, 0, Board.LaneCount - 1);
        run = info.Lane == last ? run + 1 : 1;
        last = info.Lane;
        Assert.True(run <= 2, "Same lane repeated more than allowed.");
    }

    [Fact]
    [Trait("TC", "TC-25")]
    public void PatternStrategy_CyclesAndSupportsSeek()
    {
        var strategy = new PatternSpawnStrategy(new[] { 0, 2, 1 });

        Assert.Equal(new[] { 0, 2, 1, 0 }, new[] { strategy.Next().Lane, strategy.Next().Lane, strategy.Next().Lane, strategy.Next().Lane });
        Assert.Equal(4, strategy.Position);

        strategy.Seek(1);
        Assert.Equal(2, strategy.Next().Lane);
    }

    [Fact]
    [Trait("TC", "TC-26")]
    public void PatternStrategy_RejectsInvalidLanes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PatternSpawnStrategy(new[] { 0, 4 }));
        Assert.Throws<ArgumentException>(() => new PatternSpawnStrategy(Array.Empty<int>()));
    }

    [Fact]
    [Trait("TC", "TC-27")]
    public void SpawnStrategyFactory_UsesPatternWhenConfigured()
    {
        LevelConfig level = new()
        {
            LevelId = "P",
            Mode = GameMode.Arcade,
            BaseSpeed = 3f,
            MaxSpeed = 5f,
            SpawnPattern = new[] { 3, 3 }
        };

        Assert.IsType<PatternSpawnStrategy>(SpawnStrategyFactory.Create(level));
        Assert.IsType<RandomSpawnStrategy>(SpawnStrategyFactory.Create(TestLevels.Classic()));
    }

    [Fact]
    [Trait("TC", "TC-28")]
    public void TileFactory_ReusesReleasedTiles()
    {
        var factory = new TileFactory();
        Tile first = factory.Create(TileKinds.Normal, 1, 0f, 0);

        factory.Release(first);
        Tile second = factory.Create(TileKinds.Normal, 2, 1f, 5);

        Assert.Same(first, second);
        Assert.Equal(1, factory.TotalCreated);
        Assert.Equal(2, second.Lane);
        Assert.False(second.IsHit);
    }

    [Fact]
    [Trait("TC", "TC-29")]
    public void TileFactory_SupportsNewKindWithoutChangingExistingClasses()
    {
        var factory = new TileFactory();
        Assert.Throws<ArgumentException>(() => factory.Create("bonus", 0, 0f, 0));

        // Loại ô mới = một lớp mới + một dòng Register tại điểm lắp ráp; không sửa enum/lớp cũ nào.
        factory.Register("bonus", () => new BonusTile());
        Tile created = factory.Create("bonus", 0, 0f, 0);
        Assert.Equal("bonus", created.Kind);
        Assert.Equal(5, created.BasePoints);
    }

    private sealed class BonusTile : Tile
    {
        public override string Kind => "bonus";
        public override int BasePoints => 5;
    }

    [Fact]
    [Trait("TC", "TC-30")]
    public void Spawner_KeepsOneTileSpacingAndStopsAtTotal()
    {
        var board = new Board();
        var spawner = new TileSpawner(new FixedLaneStrategy(0, 1, 2, 3), new TileFactory(), Song.Twinkle, totalTiles: 4);

        spawner.TopUp(board);

        Assert.Equal(3, board.ActiveTiles.Count); // Y = 1, 0, -1
        board.Advance(1f, 1f);                    // dịch xuống đúng 1 ô
        spawner.TopUp(board);
        Assert.Equal(4, board.ActiveTiles.Count);
        Assert.False(spawner.CanSpawn);

        board.Advance(5f, 1f);
        spawner.TopUp(board);
        Assert.Equal(4, spawner.SpawnedCount); // không sinh quá tổng
    }

    [Fact]
    [Trait("TC", "TC-31")]
    public void HighScoreTable_KeepsTopTenSortedAndRejectsZero()
    {
        var table = new HighScoreTable();
        for (int score = 1; score <= 12; score++)
        {
            table.TryAdd(new HighScoreEntry { Score = score, AchievedAt = DateTime.UnixEpoch });
        }

        Assert.Equal(HighScoreTable.MaxEntries, table.Entries.Count);
        Assert.Equal(12, table.Entries[0].Score);
        Assert.Equal(3, table.Entries[^1].Score);
        Assert.False(table.TryAdd(new HighScoreEntry { Score = 0 }));
        Assert.False(table.TryAdd(new HighScoreEntry { Score = 2 })); // thấp hơn Top 10
    }
}

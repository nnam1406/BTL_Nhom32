using PianoTiles.Core.Entities;
using PianoTiles.Core.Rules;
using Xunit;

namespace PianoTiles.Core.Tests;

/// <summary>Kiểm thử luật R2–R4, R7 — chạy không cần UI.</summary>
public class RuleEngineTests
{
    [Fact]
    [Trait("TC", "TC-01")]
    public void Tap_CorrectLane_ReturnsHit()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(), 2, 1, 0);
        int lane = session.Board.PeekTarget()!.Lane;

        TapResult result = session.Tap(lane);

        Assert.Equal(TapResult.Hit, result);
        Assert.Equal(1, session.TilesHit);
        Assert.Equal(GameState.Playing, session.State);
    }

    [Fact]
    [Trait("TC", "TC-02")]
    public void Tap_WrongLane_EndsGameWithWrongTap()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(), 2, 1, 0);
        int wrongLane = (session.Board.PeekTarget()!.Lane + 1) % Board.LaneCount;

        TapResult result = session.Tap(wrongLane);

        Assert.Equal(TapResult.WrongTap, result);
        Assert.Equal(GameState.GameOver, session.State);
        Assert.Equal(GameEndReason.WrongTap, session.EndReason);
    }

    [Fact]
    [Trait("TC", "TC-03")]
    public void Tap_WhenBoardEmpty_IsIgnored()
    {
        var board = new Board();
        var rules = new RuleEngine(TestLevels.Classic());

        TapResult result = rules.Judge(board, 0, out Tile? target);

        Assert.Equal(TapResult.Ignored, result);
        Assert.Null(target);
    }

    [Fact]
    [Trait("TC", "TC-04")]
    public void Tap_InvalidLane_Throws()
    {
        var rules = new RuleEngine(TestLevels.Classic());
        Assert.Throws<ArgumentOutOfRangeException>(() => rules.Judge(new Board(), 4, out _));
    }

    [Fact]
    [Trait("TC", "TC-05")]
    public void Update_TileReachesBottom_EndsGameWithMissed()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic());

        for (int i = 0; i < 600 && session.State == GameState.Playing; i++)
        {
            session.Update(SessionDriver.Dt);
        }

        Assert.Equal(GameState.GameOver, session.State);
        Assert.Equal(GameEndReason.Missed, session.EndReason);
    }

    [Fact]
    [Trait("TC", "TC-06")]
    public void Classic_HittingAllTiles_Wins()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(total: 5), 0, 1, 2, 3, 0);

        for (int i = 0; i < 5; i++)
        {
            Assert.Equal(TapResult.Hit, SessionDriver.TapTarget(session));
        }

        Assert.Equal(GameState.Win, session.State);
        Assert.Equal(GameEndReason.Completed, session.EndReason);
        Assert.Equal(5, session.TilesHit);
    }

    [Fact]
    [Trait("TC", "TC-07")]
    public void Zen_TimeLimitReached_EndsWithTimeUp()
    {
        // Ô đầu tiên chỉ chạm đáy sau ~1 giây, nên giới hạn 0.5 giây phải kết thúc trước khi lỡ.
        GameSession session = SessionDriver.Started(TestLevels.Zen(0.5f));

        for (int i = 0; i < 120 && session.State == GameState.Playing; i++)
        {
            session.Update(SessionDriver.Dt);
        }

        Assert.Equal(GameState.Win, session.State);
        Assert.Equal(GameEndReason.TimeUp, session.EndReason);
    }

    [Fact]
    [Trait("TC", "TC-08")]
    public void Arcade_NeverCompletes()
    {
        LevelConfig arcade = new()
        {
            LevelId = "T-ARCADE",
            Mode = GameMode.Arcade,
            BaseSpeed = 3f,
            MaxSpeed = 8f
        };
        var rules = new RuleEngine(arcade);

        Assert.False(rules.IsCompleted(10_000, 10_000f, out GameEndReason reason));
        Assert.Equal(GameEndReason.None, reason);
    }
}

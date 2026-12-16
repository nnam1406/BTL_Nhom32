using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Patterns;
using PianoTiles.Core.Rules;
using Xunit;

namespace PianoTiles.Core.Tests;

public class ScoringAndSpeedTests
{
    private static Tile NewTile(string kind = TileKinds.Normal) => new TileFactory().Create(kind, 0, 0f, 0);

    [Fact]
    [Trait("TC", "TC-09")]
    public void ComboMultiplier_IncreasesEveryComboStep()
    {
        var calculator = new ScoreCalculator(comboStep: 2);
        int[] expected = { 1, 1, 2, 2, 3 };

        foreach (int points in expected)
        {
            Assert.Equal(points, calculator.RegisterHit(NewTile()));
        }

        Assert.Equal(9, calculator.Score);
        Assert.Equal(5, calculator.Combo);
    }

    [Fact]
    [Trait("TC", "TC-10")]
    public void ResetCombo_KeepsScoreAndBestCombo()
    {
        var calculator = new ScoreCalculator(10);
        calculator.RegisterHit(NewTile());
        calculator.RegisterHit(NewTile());

        calculator.ResetCombo();

        Assert.Equal(0, calculator.Combo);
        Assert.Equal(2, calculator.Score);
        Assert.Equal(2, calculator.BestCombo);
    }

    [Fact]
    [Trait("TC", "TC-11")]
    public void GoldenTile_IsWorthThreePoints()
    {
        var calculator = new ScoreCalculator(10);
        Assert.Equal(3, calculator.RegisterHit(NewTile(TileKinds.Golden)));
    }

    [Fact]
    [Trait("TC", "TC-12")]
    public void Score_InvalidComboStep_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScoreCalculator(0));
    }

    [Fact]
    [Trait("TC", "TC-13")]
    public void Speed_GrowsLinearlyThenCapsAtMax()
    {
        var speed = new SpeedController(baseSpeed: 3f, speedStep: 0.1f, maxSpeed: 5f);

        Assert.Equal(3f, speed.SpeedAt(0));
        Assert.Equal(4.0, speed.SpeedAt(10), 3);
        Assert.Equal(5f, speed.SpeedAt(1000));
    }

    [Fact]
    [Trait("TC", "TC-14")]
    public void WrongTap_ResetsComboInSession()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(total: 20), 0, 1, 2, 3);
        SessionDriver.TapTarget(session);
        SessionDriver.TapTarget(session);
        Assert.Equal(2, session.Combo);

        int wrongLane = (session.Board.PeekTarget()!.Lane + 1) % Board.LaneCount;
        while (session.Board.PeekTarget() is { IsVisible: false })
        {
            session.Update(SessionDriver.Dt);
        }

        session.Tap(wrongLane);

        Assert.Equal(0, session.Combo);
        Assert.Equal(GameState.GameOver, session.State);
    }

    [Fact]
    [Trait("TC", "TC-15")]
    public void InvalidLevel_IsRejected()
    {
        Assert.Throws<InvalidLevelDataException>(
            () => new LevelConfig { LevelId = "X", BaseSpeed = 0f }.Validate());
        Assert.Throws<InvalidLevelDataException>(
            () => new LevelConfig { LevelId = "X", Mode = GameMode.Classic, TotalTiles = 0 }.Validate());
        Assert.Throws<InvalidLevelDataException>(
            () => new GameSession(new LevelConfig { LevelId = "X", BaseSpeed = -1f }));
    }
}

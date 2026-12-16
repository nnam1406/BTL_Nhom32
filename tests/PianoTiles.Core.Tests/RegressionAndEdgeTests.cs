using System.Diagnostics.CodeAnalysis;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Persistence;
using PianoTiles.Core.Rules;
using Xunit;

namespace PianoTiles.Core.Tests;

/// <summary>
/// Regression Test truy vết từ docs/BugLog.md (REG-xx ↔ BUG-xx) và các ca biên/đồng thời của luật chơi.
/// </summary>
public class RegressionAndEdgeTests
{
    [Fact]
    [Trait("TC", "TC-68")]
    public void REG01_TapWhileTargetNotYetVisible_IsIgnoredAndDoesNotEndTheGame()
    {
        // BUG-01: ô mục tiêu kế tiếp chưa lọt vào bàn (Y + 1 ≤ 0) từng bị coi là chạm sai/null.
        GameSession session = SessionDriver.Started(TestLevels.Classic(total: 10), 0, 1, 2, 3);
        session.Tap(session.Board.PeekTarget()!.Lane);
        session.Tap(session.Board.PeekTarget()!.Lane);
        Tile hidden = session.Board.PeekTarget()!;
        Assert.False(hidden.IsVisible);

        TapResult result = session.Tap((hidden.Lane + 1) % Board.LaneCount);

        Assert.Equal(TapResult.Ignored, result);
        Assert.Equal(GameState.Playing, session.State);
    }

    [Fact]
    [Trait("TC", "TC-69")]
    public void REG02_TileKindsAreStringIds_SoNewKindsNeedNoEnumChange()
    {
        // BUG-03: TileKind là enum → thêm loại ô mới buộc sửa enum cũ (vi phạm OCP).
        var factory = new PianoTiles.Core.Patterns.TileFactory();

        Assert.True(factory.IsRegistered(TileKinds.Normal));
        Assert.True(factory.IsRegistered("GOLDEN")); // không phân biệt hoa/thường
        Assert.False(factory.IsRegistered("custom"));
        Assert.False(factory.IsRegistered(string.Empty));
        Assert.Equal(TileKinds.Slow, factory.Create(TileKinds.Slow, 0, 0f, 0).Kind);
    }

    [Fact]
    [Trait("TC", "TC-70")]
    public void REG03_ShieldCannotCauseASoftlockInClassicMode()
    {
        // BUG-04: nếu Khiên đỡ cả ô bị lỡ thì ô đó không bao giờ được chạm → Classic không đủ số ô để thắng.
        GameSession session = SessionDriver.StartedWithKind(TestLevels.Classic(total: 6), TileKinds.Shield, 0, 1, 2, 3);
        SessionDriver.PlayPerfectly(session);

        Assert.Equal(GameState.Win, session.State);
        Assert.Equal(6, session.TilesHit);
    }

    [Fact]
    [Trait("TC", "TC-71")]
    public void Replay_RestartAfterGameOver_ReturnsToAFreshPlayableRun()
    {
        // Ca Replay của checklist 2.1 (không gắn bug): chơi lại phải dọn sạch ô, điểm, combo của ván trước.
        GameSession session = SessionDriver.Started(TestLevels.Classic(total: 10), 0, 1, 2, 3);
        SessionDriver.TapTarget(session);
        session.Tap((session.Board.PeekTarget()!.Lane + 1) % Board.LaneCount);
        Assert.Equal(GameState.GameOver, session.State);

        session.Start();

        Assert.Equal(GameState.Playing, session.State);
        Assert.Equal(GameEndReason.None, session.EndReason);
        Assert.Equal(0, session.Score);
        Assert.Equal(0, session.TilesHit);
        Assert.Equal(3, session.Board.ActiveTiles.Count);
        Assert.Equal(TapResult.Hit, session.Tap(session.Board.PeekTarget()!.Lane));
    }

    [Fact]
    [Trait("TC", "TC-72")]
    public void Edge_MissAndTimeUpInTheSameStep_MissWins()
    {
        // Luật R9: khi cùng một bước vừa lỡ ô vừa hết giờ, kiểm tra lỡ ô được xét trước → thua.
        var snapshot = new GameStateDto
        {
            LevelId = "T-ZEN",
            Elapsed = 0.995f,
            SpawnedCount = 1,
            SpawnPosition = 1,
            Tiles = { new TileDto { Lane = 0, Y = 3.99f, Kind = TileKinds.Normal, IsHit = false, Note = 0 } }
        };
        var session = new GameSession(TestLevels.Zen(1f), new FixedLaneStrategy(0, 1, 2, 3));
        session.Restore(snapshot);
        session.Resume();

        session.Update(SessionDriver.Dt);

        Assert.Equal(GameState.GameOver, session.State);
        Assert.Equal(GameEndReason.Missed, session.EndReason);
    }

    [Fact]
    [Trait("TC", "TC-73")]
    public void Edge_TapFastEnoughToCompleteTheLevelOnTheLastTile_Wins()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(total: 1), 2, 1, 0);

        Assert.Equal(TapResult.Hit, session.Tap(session.Board.PeekTarget()!.Lane));

        Assert.Equal(GameState.Win, session.State);
        Assert.Equal(GameEndReason.Completed, session.EndReason);
        Assert.Equal(TapResult.Ignored, session.Tap(0)); // sau khi thắng, lệnh chạm bị bỏ qua
    }

    [Fact]
    [Trait("TC", "TC-74")]
    public void Observer_Unsubscribed_IsNotCalledAndRaisesNoError()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(total: 30), 0, 1, 2, 3);
        int hits = 0;
        Action<Tile, int> handler = (_, _) => hits++;

        session.OnTileHit += handler;
        SessionDriver.TapTarget(session);
        session.OnTileHit -= handler;
        Exception? error = Record.Exception(() => SessionDriver.TapTarget(session));

        Assert.Null(error);
        Assert.Equal(1, hits);
        Assert.Equal(2, session.TilesHit);
    }

    [Fact]
    [Trait("TC", "TC-75")]
    public void Observer_NoSubscribersAtAll_DoesNotCauseNullReference()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(total: 8), 0, 1, 2, 3);

        Exception? error = Record.Exception(() => SessionDriver.PlayPerfectly(session));

        Assert.Null(error);
        Assert.Equal(GameState.Win, session.State);
    }

    [Fact]
    [Trait("TC", "TC-76")]
    public void Fake_InputProviderAndSpawnStrategy_DriveAWholeGameWithoutUi()
    {
        var session = new GameSession(TestLevels.Classic(total: 3), new FixedLaneStrategy(1, 1, 2));
        var loop = new GameLoop(session, new ScriptedTaps(session));
        session.Start();

        for (int i = 0; i < 20 && session.State == GameState.Playing; i++)
        {
            loop.Tick(SessionDriver.Dt);
        }

        Assert.Equal(GameState.Win, session.State);
    }

    /// <summary>Fake IInputProvider: mỗi khung hình "người chơi" chạm đúng làn của ô mục tiêu nếu đã hiện ra.</summary>
    private sealed class ScriptedTaps : IInputProvider
    {
        private readonly GameSession _session;

        public ScriptedTaps(GameSession session) => _session = session;

        public bool TryDequeue([MaybeNullWhen(false)] out IGameCommand command)
        {
            Tile? target = _session.Board.PeekTarget();
            if (_session.State == GameState.Playing && target is { IsVisible: true })
            {
                command = new PianoTiles.Core.Patterns.TapCommand(target.Lane);
                return true;
            }

            command = null!;
            return false;
        }
    }
}

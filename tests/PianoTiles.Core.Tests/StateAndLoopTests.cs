using System.Diagnostics.CodeAnalysis;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Patterns;
using PianoTiles.Core.Rules;
using Xunit;

namespace PianoTiles.Core.Tests;

public class StateAndLoopTests
{
    [Fact]
    [Trait("TC", "TC-16")]
    public void State_FollowsMenuPlayingPausedPlaying()
    {
        var session = new GameSession(TestLevels.Classic(), new FixedLaneStrategy());
        Assert.Equal(GameState.Menu, session.State);
        Assert.Equal(TapResult.Ignored, session.Tap(0));

        session.Start();
        Assert.Equal(GameState.Playing, session.State);

        session.Pause();
        Assert.Equal(GameState.Paused, session.State);

        session.Resume();
        Assert.Equal(GameState.Playing, session.State);
    }

    [Fact]
    [Trait("TC", "TC-17")]
    public void Paused_FreezesTimeAndIgnoresTaps()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic());
        session.Pause();
        float elapsedBefore = session.Elapsed;
        float yBefore = session.Board.PeekTarget()!.Y;

        for (int i = 0; i < 10; i++)
        {
            session.Update(SessionDriver.Dt);
        }

        Assert.Equal(elapsedBefore, session.Elapsed);
        Assert.Equal(yBefore, session.Board.PeekTarget()!.Y);
        Assert.Equal(TapResult.Ignored, session.Tap(0));
    }

    [Fact]
    [Trait("TC", "TC-18")]
    public void StateChanges_AreBroadcastToObservers()
    {
        var session = new GameSession(TestLevels.Classic(), new FixedLaneStrategy());
        var seen = new List<GameState>();
        session.OnStateChanged += seen.Add;

        session.Start();
        session.Pause();

        Assert.Equal(new[] { GameState.Playing, GameState.Paused }, seen);
    }

    [Fact]
    [Trait("TC", "TC-19")]
    public void Hit_RaisesTileHitAndScoreChanged()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(), 1);
        Tile? hitTile = null;
        int lastScore = -1;
        session.OnTileHit += (tile, _) => hitTile = tile;
        session.OnScoreChanged += (score, _) => lastScore = score;

        session.Tap(1);

        Assert.NotNull(hitTile);
        Assert.Equal(1, lastScore);
    }

    [Fact]
    [Trait("TC", "TC-20")]
    public void GameLoop_UsesFixedStepAndExecutesCommands()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(), 3);
        var input = new ScriptedInput();
        input.Enqueue(new TapCommand(3));
        var loop = new GameLoop(session, input);

        int steps = loop.Tick(0.04f); // 0.04 / (1/60) = 2.4 → 2 bước cố định

        Assert.Equal(2, steps);
        Assert.Equal(1, session.TilesHit);
    }

    [Fact]
    [Trait("TC", "TC-21")]
    public void GameLoop_ClampsHugeFrameTime()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic(), 0);
        var loop = new GameLoop(session, new ScriptedInput());

        int steps = loop.Tick(10f); // bị chặn ở MaxFrameTime = 0.25 s → tối đa ~15 bước

        Assert.InRange(steps, 1, 16);
    }

    [Fact]
    [Trait("TC", "TC-22")]
    public void TogglePauseCommand_PausesAndResumes()
    {
        GameSession session = SessionDriver.Started(TestLevels.Classic());
        var input = new ScriptedInput();
        var loop = new GameLoop(session, input);

        input.Enqueue(new TogglePauseCommand());
        loop.Tick(0f);
        Assert.Equal(GameState.Paused, session.State);

        input.Enqueue(new TogglePauseCommand());
        loop.Tick(0f);
        Assert.Equal(GameState.Playing, session.State);
    }

    [Fact]
    [Trait("TC", "TC-23")]
    public void Core_DoesNotReferenceGraphicsOrEngineAssemblies()
    {
        string[] forbidden = { "System.Windows.Forms", "System.Drawing", "UnityEngine", "PresentationFramework" };
        string?[] referenced = typeof(GameSession).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

        foreach (string name in forbidden)
        {
            Assert.DoesNotContain(referenced, r => r != null && r.StartsWith(name, StringComparison.Ordinal));
        }
    }

    private sealed class ScriptedInput : IInputProvider
    {
        private readonly Queue<IGameCommand> _commands = new();

        public void Enqueue(IGameCommand command) => _commands.Enqueue(command);

        public bool TryDequeue([MaybeNullWhen(false)] out IGameCommand command) =>
            _commands.TryDequeue(out command);
    }
}

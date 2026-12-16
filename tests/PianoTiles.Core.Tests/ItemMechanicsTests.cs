using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Patterns;
using PianoTiles.Core.Persistence;
using PianoTiles.Core.Rules;
using Xunit;

namespace PianoTiles.Core.Tests;

/// <summary>Kiểm thử hai cơ chế item (ô Chậm, ô Khiên) và khả năng mở rộng loại ô mới (OCP).</summary>
public class ItemMechanicsTests
{
    private static GameStateDto Snapshot(string kind, int taps)
    {
        GameSession session = SessionDriver.StartedWithKind(TestLevels.Classic(total: 30), kind, 0, 1, 2, 3);
        for (int i = 0; i < taps; i++)
        {
            SessionDriver.TapTarget(session);
        }

        return session.CreateSnapshot();
    }

    private static GameSession FreshSession(string kind) =>
        new(TestLevels.Classic(total: 30), new FixedLaneStrategy(0, 1, 2, 3) { Kind = kind });

    [Fact]
    [Trait("TC", "TC-39")]
    public void TileOnHit_IsPolymorphic_OnlySpecialTilesTouchTheTarget()
    {
        var fake = new RecordingEffectTarget();

        new NormalTile().OnHit(fake);
        new GoldenTile().OnHit(fake);
        Assert.Equal(0, fake.SlowCalls + fake.ShieldCalls);

        new SlowTile().OnHit(fake);
        Assert.Equal(1, fake.SlowCalls);
        Assert.Equal(0, fake.ShieldCalls);

        new ShieldTile().OnHit(fake);
        Assert.Equal(1, fake.SlowCalls);
        Assert.Equal(1, fake.ShieldCalls);

        Assert.Throws<ArgumentNullException>(() => new SlowTile().OnHit(null!));
    }

    [Fact]
    [Trait("TC", "TC-40")]
    public void SlowTile_Hit_StartsSlowEffectAndExpiresAfterConfiguredSeconds()
    {
        LevelConfig level = TestLevels.Classic(total: 30, slowSeconds: 0.5f, slowFactor: 0.5f);
        GameSession session = SessionDriver.StartedWithKind(level, TileKinds.Slow, 0, 1, 2, 3);
        var effects = new List<GameEffect>();
        session.OnEffect += effects.Add;

        SessionDriver.TapTarget(session);

        Assert.Equal(0.5f, session.SlowRemaining);
        Assert.Equal(session.CurrentSpeed * 0.5f, session.EffectiveSpeed);

        for (int i = 0; i < 40; i++) // 0,67 giây > 0,5 giây
        {
            session.Update(SessionDriver.Dt);
        }

        Assert.Equal(0f, session.SlowRemaining);
        Assert.Equal(session.CurrentSpeed, session.EffectiveSpeed);
        Assert.Equal(GameState.Playing, session.State);
        Assert.Equal(new[] { GameEffect.SlowStarted, GameEffect.SlowEnded }, effects);
    }

    [Fact]
    [Trait("TC", "TC-41")]
    public void SlowTile_Hit_HalvesTheFallingDistance()
    {
        LevelConfig level = TestLevels.Classic(total: 30); // Slow 3 giây, hệ số 0,5
        GameSession slowed = SessionDriver.StartedWithKind(level, TileKinds.Slow, 0, 1, 2, 3);
        GameSession normal = SessionDriver.Started(level, 0, 1, 2, 3);
        SessionDriver.TapTarget(slowed);
        SessionDriver.TapTarget(normal);

        float slowedStart = slowed.Board.PeekTarget()!.Y;
        float normalStart = normal.Board.PeekTarget()!.Y;
        for (int i = 0; i < 10; i++)
        {
            slowed.Update(SessionDriver.Dt);
            normal.Update(SessionDriver.Dt);
        }

        float slowedDistance = slowed.Board.PeekTarget()!.Y - slowedStart;
        float normalDistance = normal.Board.PeekTarget()!.Y - normalStart;
        Assert.InRange(slowedDistance / normalDistance, 0.49f, 0.51f);
    }

    [Fact]
    [Trait("TC", "TC-42")]
    public void ShieldTile_Hit_BlocksExactlyOneWrongTap()
    {
        GameSession session = SessionDriver.StartedWithKind(TestLevels.Classic(total: 30), TileKinds.Shield, 0, 1, 2, 3);
        var effects = new List<GameEffect>();
        session.OnEffect += effects.Add;

        SessionDriver.TapTarget(session);
        Assert.Equal(1, session.ShieldCharges);
        int comboBefore = session.Combo;
        int wrongLane = (session.Board.PeekTarget()!.Lane + 1) % Board.LaneCount;

        Assert.Equal(TapResult.Blocked, session.Tap(wrongLane));
        Assert.Equal(GameState.Playing, session.State);
        Assert.Equal(0, session.ShieldCharges);
        Assert.Equal(comboBefore, session.Combo);

        Assert.Equal(TapResult.WrongTap, session.Tap(wrongLane));
        Assert.Equal(GameState.GameOver, session.State);
        Assert.Equal(new[] { GameEffect.ShieldGained, GameEffect.ShieldUsed }, effects);
    }

    [Fact]
    [Trait("TC", "TC-43")]
    public void Shield_NeverStacksBeyondOne()
    {
        GameSession session = SessionDriver.StartedWithKind(TestLevels.Classic(total: 30), TileKinds.Shield, 0, 1, 2, 3);

        SessionDriver.TapTarget(session);
        SessionDriver.TapTarget(session);

        Assert.Equal(1, session.ShieldCharges);
    }

    [Fact]
    [Trait("TC", "TC-44")]
    public void Shield_DoesNotAbsorbAMissedTile()
    {
        // Nếu Khiên đỡ cả ô bị lỡ thì Classic không bao giờ đủ số ô để thắng (softlock) → chỉ đỡ chạm sai làn.
        GameSession session = SessionDriver.StartedWithKind(TestLevels.Classic(total: 30), TileKinds.Shield, 0, 1, 2, 3);
        SessionDriver.TapTarget(session);
        Assert.Equal(1, session.ShieldCharges);

        for (int i = 0; i < 600 && session.State == GameState.Playing; i++)
        {
            session.Update(SessionDriver.Dt);
        }

        Assert.Equal(GameState.GameOver, session.State);
        Assert.Equal(GameEndReason.Missed, session.EndReason);
    }

    [Fact]
    [Trait("TC", "TC-45")]
    public void Replay_ClearsEffectsAndCountersOfThePreviousRun()
    {
        GameSession session = SessionDriver.StartedWithKind(TestLevels.Classic(total: 30), TileKinds.Slow, 0, 1, 2, 3);
        SessionDriver.TapTarget(session);
        session.Update(SessionDriver.Dt);

        session.Start();

        Assert.Equal(GameState.Playing, session.State);
        Assert.Equal(0, session.Score);
        Assert.Equal(0, session.Combo);
        Assert.Equal(0, session.TilesHit);
        Assert.Equal(0f, session.Elapsed);
        Assert.Equal(0f, session.SlowRemaining);
        Assert.Equal(0, session.ShieldCharges);
        Assert.Equal(3, session.Board.ActiveTiles.Count);
        Assert.Equal(3, session.Spawner.SpawnedCount);
    }

    [Fact]
    [Trait("TC", "TC-46")]
    public void SnapshotRestore_KeepsShieldAndSlowState()
    {
        GameSession shield = SessionDriver.StartedWithKind(TestLevels.Classic(total: 30), TileKinds.Shield, 0, 1, 2, 3);
        SessionDriver.TapTarget(shield);
        GameSession restoredShield = FreshSession(TileKinds.Shield);
        restoredShield.Restore(shield.CreateSnapshot());
        Assert.Equal(1, restoredShield.ShieldCharges);

        GameSession slow = SessionDriver.StartedWithKind(TestLevels.Classic(total: 30), TileKinds.Slow, 0, 1, 2, 3);
        SessionDriver.TapTarget(slow);
        for (int i = 0; i < 10; i++)
        {
            slow.Update(SessionDriver.Dt);
        }

        GameSession restoredSlow = FreshSession(TileKinds.Slow);
        restoredSlow.Restore(slow.CreateSnapshot());
        Assert.Equal(slow.SlowRemaining, restoredSlow.SlowRemaining);
        Assert.Equal(slow.EffectiveSpeed, restoredSlow.EffectiveSpeed);
    }

    [Fact]
    [Trait("TC", "TC-47")]
    public void Restore_RejectsInvalidEffectDataAndUnknownTileKinds()
    {
        GameSession target = FreshSession(TileKinds.Normal);

        GameStateDto tooManyShields = Snapshot(TileKinds.Normal, 1);
        tooManyShields.ShieldCharges = 2;
        Assert.Throws<SaveCorruptedException>(() => target.Restore(tooManyShields));

        GameStateDto negativeSlow = Snapshot(TileKinds.Normal, 1);
        negativeSlow.SlowRemaining = -1f;
        Assert.Throws<SaveCorruptedException>(() => target.Restore(negativeSlow));

        GameStateDto nanSlow = Snapshot(TileKinds.Normal, 1);
        nanSlow.SlowRemaining = float.NaN;
        Assert.Throws<SaveCorruptedException>(() => target.Restore(nanSlow));

        GameStateDto unknownKind = Snapshot(TileKinds.Normal, 1);
        unknownKind.Tiles[0].Kind = "does-not-exist";
        Assert.Throws<SaveCorruptedException>(() => target.Restore(unknownKind));

        GameStateDto emptyKind = Snapshot(TileKinds.Normal, 1);
        emptyKind.Tiles[0].Kind = string.Empty;
        Assert.Throws<SaveCorruptedException>(() => target.Restore(emptyKind));
    }

    [Fact]
    [Trait("TC", "TC-48")]
    public void Restore_AcceptsKindNamesInAnyCase_ForOlderSaveFiles()
    {
        GameStateDto snapshot = Snapshot(TileKinds.Normal, 1);
        foreach (TileDto tile in snapshot.Tiles)
        {
            tile.Kind = tile.Kind.ToUpperInvariant(); // tệp lưu cũ ghi "Normal"
        }

        GameSession restored = FreshSession(TileKinds.Normal);
        restored.Restore(snapshot);

        Assert.All(restored.Board.ActiveTiles, t => Assert.Equal(TileKinds.Normal, t.Kind));
    }

    [Fact]
    [Trait("TC", "TC-49")]
    public void NewTileKind_CanBeAddedByRegisteringAClass_WithoutChangingExistingCode()
    {
        var factory = new TileFactory();
        factory.Register("bonus", () => new BonusTile());
        var session = new GameSession(
            TestLevels.Classic(total: 5),
            new FixedLaneStrategy(0, 1, 2, 3) { Kind = "bonus" },
            factory);
        session.Start();

        SessionDriver.TapTarget(session);

        Assert.Equal(5, session.Score); // điểm gốc của lớp mới × hệ số combo 1
    }

    [Fact]
    [Trait("TC", "TC-50")]
    public void NewTileKind_SpawnedFromLevelJsonAlone_PlaysEndToEnd()
    {
        // Live OCP: lớp mới + Register + một dòng "extraTileChances" trong level; không sửa Spawner/Strategy/GameSession.
        var factory = new TileFactory();
        factory.Register("bonus", () => new BonusTile());
        var level = new LevelConfig
        {
            LevelId = "T-EXTRA",
            Mode = GameMode.Classic,
            TotalTiles = 3,
            Seed = 11,
            ExtraTileChances = new Dictionary<string, double> { ["bonus"] = 1d }
        };
        var session = new GameSession(level, spawnStrategy: null, factory);
        var kinds = new List<string>();
        session.OnTileHit += (tile, _) => kinds.Add(tile.Kind);

        session.Start();
        SessionDriver.PlayPerfectly(session);

        Assert.Equal(GameState.Win, session.State);
        Assert.Equal(new[] { "bonus", "bonus", "bonus" }, kinds);
        Assert.Equal(15, session.Score);
    }

    [Fact]
    [Trait("TC", "TC-51")]
    public void InvalidItemSettings_AreRejectedByLevelValidation()
    {
        Assert.Throws<InvalidLevelDataException>(() => new LevelConfig { LevelId = "X", TotalTiles = 3, SlowFactor = 0f }.Validate());
        Assert.Throws<InvalidLevelDataException>(() => new LevelConfig { LevelId = "X", TotalTiles = 3, SlowFactor = 1.5f }.Validate());
        Assert.Throws<InvalidLevelDataException>(() => new LevelConfig { LevelId = "X", TotalTiles = 3, SlowSeconds = 0f }.Validate());
        Assert.Throws<InvalidLevelDataException>(() => new LevelConfig { LevelId = "X", TotalTiles = 3, SlowChance = -0.1 }.Validate());
        Assert.Throws<InvalidLevelDataException>(() =>
            new LevelConfig { LevelId = "X", TotalTiles = 3, GoldenChance = 0.5, SlowChance = 0.4, ShieldChance = 0.2 }.Validate());

        Assert.Throws<InvalidLevelDataException>(() =>
            new LevelConfig { LevelId = "X", TotalTiles = 3, ExtraTileChances = new Dictionary<string, double> { ["bomb"] = 1.5d } }.Validate());
        Assert.Throws<InvalidLevelDataException>(() =>
            new LevelConfig { LevelId = "X", TotalTiles = 3, GoldenChance = 0.6, ExtraTileChances = new Dictionary<string, double> { ["bomb"] = 0.5d } }.Validate());

        new LevelConfig { LevelId = "X", TotalTiles = 3, GoldenChance = 0.5, SlowChance = 0.25, ShieldChance = 0.25 }.Validate();
    }

    private sealed class RecordingEffectTarget : IEffectTarget
    {
        public int SlowCalls { get; private set; }
        public int ShieldCalls { get; private set; }

        public void ActivateSlow() => SlowCalls++;

        public void GrantShield() => ShieldCalls++;
    }

    private sealed class BonusTile : Tile
    {
        public override string Kind => "bonus";
        public override int BasePoints => 5;
    }
}

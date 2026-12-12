using PianoTiles.Core.AI;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Patterns;
using PianoTiles.Core.Persistence;

namespace PianoTiles.Core.Rules;

/// <summary>
/// Context của State Pattern và Subject của Observer Pattern. Điều phối một ván chơi:
/// bàn chơi, luật, điểm, tốc độ, sinh ô. Không biết gì về giao diện hay game engine (C# thuần).
/// </summary>
public sealed class GameSession : IEffectTarget
{
    private readonly ITileFactory _factory;
    private readonly ISpawnStrategy _strategy;
    private readonly Song _song;
    private IGameState _state;

    public GameSession(
        LevelConfig level,
        ISpawnStrategy? spawnStrategy = null,
        ITileFactory? factory = null,
        Song? song = null)
    {
        ArgumentNullException.ThrowIfNull(level);
        level.Validate();

        Level = level;
        _factory = factory ?? new TileFactory();
        _song = song ?? Song.Twinkle;
        _strategy = spawnStrategy ?? SpawnStrategyFactory.Create(level, _song);

        Rules = new RuleEngine(level);
        Speed = new SpeedController(level.BaseSpeed, level.SpeedStep, level.MaxSpeed);
        Board = new Board();
        Spawner = new TileSpawner(_strategy, _factory, _song, level.TotalTiles);
        Scoring = new ScoreCalculator(level.ComboStep);
        _state = new MenuState();
    }

    // ---- Observer (Subject): View/Audio đăng ký, Core không biết View tồn tại ----

    /// <summary>Phát khi trạng thái ván chơi đổi.</summary>
    public event Action<GameState>? OnStateChanged;

    /// <summary>Phát khi chạm đúng một ô: (ô, điểm nhận được).</summary>
    public event Action<Tile, int>? OnTileHit;

    /// <summary>Phát khi điểm/combo đổi: (score, combo).</summary>
    public event Action<int, int>? OnScoreChanged;

    /// <summary>Phát khi ván chơi kết thúc (thắng hoặc thua).</summary>
    public event Action<GameEndReason>? OnGameEnded;

    /// <summary>Phát khi ô Chậm/Khiên có hiệu lực hoặc hết hiệu lực.</summary>
    public event Action<GameEffect>? OnEffect;

    public LevelConfig Level { get; }

    /// <summary>Bài nhạc của ván (bài mặc định nếu màn không khai báo).</summary>
    public Song Song => _song;
    public RuleEngine Rules { get; }
    public SpeedController Speed { get; }
    public Board Board { get; }
    public TileSpawner Spawner { get; }
    public ScoreCalculator Scoring { get; private set; }

    public GameState State => _state.Id;
    public GameEndReason EndReason { get; private set; }
    public int TilesHit { get; private set; }
    public float Elapsed { get; private set; }
    public int Score => Scoring.Score;
    public int Combo => Scoring.Combo;
    public float CurrentSpeed => Speed.SpeedAt(TilesHit);

    /// <summary>Số giây Chậm còn lại (0 = không đang Chậm).</summary>
    public float SlowRemaining { get; private set; }

    /// <summary>Số Khiên đang giữ. Bất biến: 0 hoặc 1.</summary>
    public int ShieldCharges { get; private set; }

    /// <summary>Tốc độ rơi thực tế = tốc độ theo tiến trình × hệ số Chậm (nếu đang Chậm).</summary>
    public float EffectiveSpeed => SlowRemaining > 0f ? CurrentSpeed * Level.SlowFactor : CurrentSpeed;

    // ---- API công khai ----

    /// <summary>Bắt đầu (hoặc chơi lại) ván: đặt lại mọi thứ rồi vào trạng thái Playing.</summary>
    public void Start()
    {
        ResetRun();
        Spawner.TopUp(Board);
        ChangeState(new PlayingState());
        OnScoreChanged?.Invoke(Score, Combo);
    }

    public void Pause() => _state.Pause(this);

    public void Resume() => _state.Resume(this);

    public void TogglePause()
    {
        if (State == GameState.Playing)
        {
            Pause();
        }
        else if (State == GameState.Paused)
        {
            Resume();
        }
    }

    /// <summary>Cập nhật một bước thời gian cố định (gọi từ GameLoop).</summary>
    public void Update(float deltaTime) => _state.Update(this, deltaTime);

    public TapResult Tap(int lane) => _state.Tap(this, lane);

    // ---- Lưu / tải ----

    public GameStateDto CreateSnapshot(DateTime? savedAt = null)
    {
        var dto = new GameStateDto
        {
            LevelId = Level.LevelId,
            Score = Score,
            Combo = Combo,
            TilesHit = TilesHit,
            Elapsed = Elapsed,
            SpawnedCount = Spawner.SpawnedCount,
            SpawnPosition = _strategy.Position,
            SlowRemaining = SlowRemaining,
            ShieldCharges = ShieldCharges,
            SavedAt = savedAt ?? DateTime.UtcNow
        };

        foreach (Tile tile in Board.ActiveTiles)
        {
            dto.Tiles.Add(new TileDto
            {
                Lane = tile.Lane,
                Y = tile.Y,
                Kind = tile.Kind,
                IsHit = tile.IsHit,
                Note = tile.Note
            });
        }

        return dto;
    }

    /// <summary>Khôi phục ván chơi từ ảnh chụp; ván vào trạng thái Paused để người chơi sẵn sàng.</summary>
    /// <exception cref="SaveCorruptedException">Dữ liệu lưu không hợp lệ hoặc thuộc màn khác.</exception>
    public void Restore(GameStateDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ValidateSnapshot(dto);

        ResetRun();
        foreach (TileDto tileDto in dto.Tiles.OrderByDescending(t => t.Y))
        {
            Tile tile = _factory.Create(tileDto.Kind, tileDto.Lane, tileDto.Y, tileDto.Note);
            if (tileDto.IsHit)
            {
                tile.MarkHit();
            }

            Board.Add(tile);
        }

        Scoring.Restore(dto.Score, dto.Combo);
        TilesHit = dto.TilesHit;
        Elapsed = dto.Elapsed;
        Spawner.Restore(dto.SpawnedCount);
        _strategy.Seek(dto.SpawnPosition);
        SlowRemaining = dto.SlowRemaining;
        ShieldCharges = dto.ShieldCharges;

        ChangeState(new PausedState());
        OnScoreChanged?.Invoke(Score, Combo);
    }

    // ---- Dành cho các lớp State (cùng assembly) ----

    internal void ChangeState(IGameState next)
    {
        _state = next;
        next.Enter(this);
        OnStateChanged?.Invoke(next.Id);
    }

    /// <summary>Một khung Update khi đang chơi: di chuyển → kiểm tra lỡ → sinh ô → kiểm tra kết thúc.</summary>
    internal void StepPlaying(float deltaTime)
    {
        Elapsed += deltaTime;
        Board.Advance(deltaTime, EffectiveSpeed);
        Board.RemoveExited(_factory.Release);
        TickEffects(deltaTime);

        if (Rules.IsMissed(Board))
        {
            Finish(won: false, GameEndReason.Missed);
            return;
        }

        Spawner.TopUp(Board);

        if (Rules.IsCompleted(TilesHit, Elapsed, out GameEndReason reason))
        {
            Finish(won: true, reason);
        }
    }

    internal TapResult ProcessTap(int lane)
    {
        TapResult result = Rules.Judge(Board, lane, out Tile? target);
        switch (result)
        {
            case TapResult.Hit:
                RegisterHit(target!);
                break;
            case TapResult.WrongTap when ShieldCharges > 0:
                // Khiên đỡ một lần chạm sai: ván tiếp tục, combo được giữ nguyên.
                ShieldCharges--;
                OnEffect?.Invoke(GameEffect.ShieldUsed);
                result = TapResult.Blocked;
                break;
            case TapResult.WrongTap:
                Scoring.ResetCombo();
                OnScoreChanged?.Invoke(Score, Combo);
                Finish(won: false, GameEndReason.WrongTap);
                break;
        }

        return result;
    }

    // ---- Nội bộ ----

    private void RegisterHit(Tile tile)
    {
        Board.MarkHit(tile);
        TilesHit++;
        int points = Scoring.RegisterHit(tile);
        tile.OnHit(this); // đa hình: ô Chậm/Khiên tác động qua IEffectTarget
        OnTileHit?.Invoke(tile, points);
        OnScoreChanged?.Invoke(Score, Combo);

        if (Rules.IsCompleted(TilesHit, Elapsed, out GameEndReason reason))
        {
            Finish(won: true, reason);
        }
    }

    void IEffectTarget.ActivateSlow()
    {
        SlowRemaining = Level.SlowSeconds;
        OnEffect?.Invoke(GameEffect.SlowStarted);
    }

    void IEffectTarget.GrantShield()
    {
        ShieldCharges = 1;
        OnEffect?.Invoke(GameEffect.ShieldGained);
    }

    private void TickEffects(float deltaTime)
    {
        if (SlowRemaining <= 0f)
        {
            return;
        }

        SlowRemaining = MathF.Max(0f, SlowRemaining - deltaTime);
        if (SlowRemaining == 0f)
        {
            OnEffect?.Invoke(GameEffect.SlowEnded);
        }
    }

    private void Finish(bool won, GameEndReason reason)
    {
        EndReason = reason;
        ChangeState(won ? new WinState() : new GameOverState());
        OnGameEnded?.Invoke(reason);
    }

    private void ResetRun()
    {
        Board.Clear(_factory.Release);
        Spawner.Reset();
        _strategy.Seek(0);
        Scoring = new ScoreCalculator(Level.ComboStep);
        TilesHit = 0;
        Elapsed = 0f;
        SlowRemaining = 0f;
        ShieldCharges = 0;
        EndReason = GameEndReason.None;
    }

    private void ValidateSnapshot(GameStateDto dto)
    {
        if (dto.LevelId != Level.LevelId)
        {
            throw new SaveCorruptedException(
                $"Save belongs to level '{dto.LevelId}', but the current level is '{Level.LevelId}'.");
        }

        if (dto.Score < 0 || dto.Combo < 0 || dto.TilesHit < 0 || dto.SpawnedCount < 0 || dto.SpawnPosition < 0)
        {
            throw new SaveCorruptedException("Save contains negative counters.");
        }

        if (!float.IsFinite(dto.Elapsed) || dto.Elapsed < 0f)
        {
            throw new SaveCorruptedException("Save contains an invalid elapsed time.");
        }

        if (!float.IsFinite(dto.SlowRemaining) || dto.SlowRemaining < 0f)
        {
            throw new SaveCorruptedException("Save contains an invalid slow-effect timer.");
        }

        if (dto.ShieldCharges is < 0 or > 1)
        {
            throw new SaveCorruptedException("Save contains an invalid shield count.");
        }

        if (dto.Tiles == null)
        {
            throw new SaveCorruptedException("Save contains no tile list.");
        }

        foreach (TileDto tile in dto.Tiles)
        {
            if (tile.Lane < 0 || tile.Lane >= Board.LaneCount)
            {
                throw new SaveCorruptedException($"Save contains a tile in invalid lane {tile.Lane}.");
            }

            if (!float.IsFinite(tile.Y))
            {
                throw new SaveCorruptedException("Save contains a tile with an invalid position.");
            }

            if (!_factory.IsRegistered(tile.Kind))
            {
                throw new SaveCorruptedException($"Save contains an unknown tile kind '{tile.Kind}'.");
            }
        }
    }
}

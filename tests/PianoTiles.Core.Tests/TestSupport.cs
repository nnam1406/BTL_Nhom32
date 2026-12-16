using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Rules;
using Xunit;

namespace PianoTiles.Core.Tests;

internal static class TestLevels
{
    public static LevelConfig Classic(
        int total = 5,
        int comboStep = 10,
        float slowSeconds = 3f,
        float slowFactor = 0.5f) => new()
    {
        LevelId = "T-CLASSIC",
        Name = "Test classic",
        Mode = GameMode.Classic,
        TotalTiles = total,
        BaseSpeed = 3f,
        SpeedStep = 0.05f,
        MaxSpeed = 8f,
        ComboStep = comboStep,
        SlowSeconds = slowSeconds,
        SlowFactor = slowFactor
    };

    public static LevelConfig Zen(float seconds) => new()
    {
        LevelId = "T-ZEN",
        Name = "Test zen",
        Mode = GameMode.Zen,
        TotalTiles = 0,
        TimeLimitSeconds = seconds,
        BaseSpeed = 3f,
        SpeedStep = 0.05f,
        MaxSpeed = 8f
    };
}

/// <summary>Strategy giả: làn cố định, cho kết quả xác định để test.</summary>
internal sealed class FixedLaneStrategy : ISpawnStrategy
{
    private readonly int[] _lanes;

    public FixedLaneStrategy(params int[] lanes)
    {
        _lanes = lanes.Length > 0 ? lanes : new[] { 0, 1, 2, 3 };
    }

    public int Position { get; private set; }

    /// <summary>Loại ô mà Strategy giả này luôn sinh ra (mặc định ô thường).</summary>
    public string Kind { get; init; } = TileKinds.Normal;

    public SpawnInfo Next()
    {
        int lane = _lanes[Position % _lanes.Length];
        Position++;
        return new SpawnInfo(lane, Kind);
    }

    public void Seek(int position) => Position = position;
}

/// <summary>Fake ISaveStorage lưu trong bộ nhớ: kiểm thử luồng lưu/tải mà không cần đĩa (DIP).</summary>
internal sealed class InMemorySaveStorage : ISaveStorage
{
    private readonly Dictionary<string, PianoTiles.Core.Persistence.GameStateDto> _slots = new();

    public int SaveCalls { get; private set; }

    public bool Exists(string slot) => _slots.ContainsKey(slot);

    public void Save(string slot, PianoTiles.Core.Persistence.GameStateDto state)
    {
        _slots[slot] = state;
        SaveCalls++;
    }

    public PianoTiles.Core.Persistence.GameStateDto Load(string slot) =>
        _slots.TryGetValue(slot, out PianoTiles.Core.Persistence.GameStateDto? state)
            ? state
            : throw new FileNotFoundException($"No data in slot '{slot}'.");
}

/// <summary>Fake ISongLoader trả bài nhạc dựng sẵn trong bộ nhớ.</summary>
internal sealed class InMemorySongLoader : ISongLoader
{
    private readonly List<Song> _songs;

    public InMemorySongLoader(params Song[] songs) => _songs = songs.ToList();

    public IReadOnlyList<Song> LoadAll() => _songs;

    public Song Load(string songId) =>
        _songs.FirstOrDefault(s => s.Id == songId)
        ?? throw new PianoTiles.Core.Exceptions.InvalidSongDataException($"Song '{songId}' was not found.");
}

internal static class SessionDriver
{
    public const float Dt = 1f / 60f;

    public static GameSession Started(LevelConfig level, params int[] lanes)
    {
        var session = new GameSession(level, new FixedLaneStrategy(lanes));
        session.Start();
        return session;
    }

    /// <summary>Như <see cref="Started"/> nhưng mọi ô sinh ra thuộc loại <paramref name="kind"/>.</summary>
    public static GameSession StartedWithKind(LevelConfig level, string kind, params int[] lanes)
    {
        var session = new GameSession(level, new FixedLaneStrategy(lanes) { Kind = kind });
        session.Start();
        return session;
    }

    /// <summary>
    /// Người chơi hoàn hảo: chạm ngay khi ô mục tiêu hiện ra, nếu chưa thì để thời gian trôi.
    /// Dừng khi ván kết thúc hoặc hết <paramref name="maxSteps"/> bước. Trả về số bước đã dùng.
    /// </summary>
    public static int PlayPerfectly(GameSession session, int maxSteps = 200_000)
    {
        int steps = 0;
        while (session.State == GameState.Playing && steps++ < maxSteps)
        {
            Tile? target = session.Board.PeekTarget();
            if (target is { IsVisible: true })
            {
                session.Tap(target.Lane);
            }
            else
            {
                session.Update(Dt);
            }
        }

        return steps;
    }

    /// <summary>
    /// Chờ cho ô mục tiêu được sinh ra và hiện ra (người chơi nhanh hơn tốc độ cuộn thì phải đợi),
    /// rồi chạm đúng làn của nó.
    /// </summary>
    public static TapResult TapTarget(GameSession session)
    {
        int guard = 0;
        while ((session.Board.PeekTarget() is null or { IsVisible: false }) && guard++ < 1200)
        {
            session.Update(Dt);
        }

        Tile? target = session.Board.PeekTarget();
        Assert.NotNull(target);
        return session.Tap(target!.Lane);
    }
}

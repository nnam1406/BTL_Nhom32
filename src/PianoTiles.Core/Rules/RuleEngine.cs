using PianoTiles.Core.Entities;

namespace PianoTiles.Core.Rules;

/// <summary>Toàn bộ luật thắng/thua R2–R4, R7 tập trung tại đây (không có luật ẩn).</summary>
public sealed class RuleEngine
{
    private readonly LevelConfig _level;

    public RuleEngine(LevelConfig level)
    {
        ArgumentNullException.ThrowIfNull(level);
        _level = level;
    }

    /// <summary>
    /// R2/R3: chạm đúng làn của ô mục tiêu → Hit; chạm làn khác → WrongTap;
    /// không có ô mục tiêu hoặc ô chưa hiện ra → Ignored. Độ phức tạp O(1).
    /// </summary>
    public TapResult Judge(Board board, int lane, out Tile? target)
    {
        ArgumentNullException.ThrowIfNull(board);
        if (lane < 0 || lane >= Board.LaneCount)
        {
            throw new ArgumentOutOfRangeException(nameof(lane), lane, "Lane must be within [0, 3].");
        }

        target = board.PeekTarget();
        if (target == null || !target.IsVisible)
        {
            target = null;
            return TapResult.Ignored;
        }

        return target.Lane == lane ? TapResult.Hit : TapResult.WrongTap;
    }

    /// <summary>R4: ô mục tiêu chạm vạch đáy mà chưa chạm → thua.</summary>
    public bool IsMissed(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        return board.FindMissed() != null;
    }

    /// <summary>R7: Classic đủ N ô → thắng; Zen hết giờ → kết thúc; Arcade không có thắng.</summary>
    public bool IsCompleted(int tilesHit, float elapsed, out GameEndReason reason)
    {
        reason = GameEndReason.None;
        switch (_level.Mode)
        {
            case GameMode.Classic when tilesHit >= _level.TotalTiles:
                reason = GameEndReason.Completed;
                return true;
            case GameMode.Zen when elapsed >= _level.TimeLimitSeconds:
                reason = GameEndReason.TimeUp;
                return true;
            default:
                return false;
        }
    }
}

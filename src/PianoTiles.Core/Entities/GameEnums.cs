namespace PianoTiles.Core.Entities;

/// <summary>Vòng đời của một ván chơi (State Machine, xem docs/StateMachine.puml).</summary>
public enum GameState { Menu, Playing, Paused, Win, GameOver }

/// <summary>Chế độ chơi: Classic (đủ N ô), Arcade (vô hạn), Zen (hết giờ).</summary>
public enum GameMode { Classic, Arcade, Zen }

/// <summary>Kết quả của một lần chạm.</summary>
public enum TapResult
{
    /// <summary>Chạm đúng ô mục tiêu.</summary>
    Hit,
    /// <summary>Chạm sai làn → thua.</summary>
    WrongTap,
    /// <summary>Chạm sai làn nhưng Khiên đã đỡ: ván tiếp tục, Khiên mất đi.</summary>
    Blocked,
    /// <summary>Không có hiệu lực (đang Pause/Menu, hoặc ô mục tiêu chưa hiện ra).</summary>
    Ignored
}

/// <summary>Lý do kết thúc ván chơi.</summary>
public enum GameEndReason { None, WrongTap, Missed, Completed, TimeUp }

/// <summary>Hiệu ứng đặc biệt do ô Slow/Shield kích hoạt (phát qua sự kiện để View/Audio phản hồi).</summary>
public enum GameEffect { SlowStarted, SlowEnded, ShieldGained, ShieldUsed }

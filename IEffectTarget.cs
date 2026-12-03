namespace PianoTiles.Core.Interfaces;

/// <summary>
/// Giao diện hẹp (ISP) mà một ô được phép dùng để tác động lên ván chơi khi bị chạm.
/// Ô chỉ thấy hai thao tác này, không thấy toàn bộ GameSession.
/// </summary>
public interface IEffectTarget
{
    /// <summary>Làm chậm tốc độ rơi trong một khoảng thời gian (thông số lấy từ LevelConfig).</summary>
    void ActivateSlow();

    /// <summary>Nhận một Khiên: đỡ đúng một lần chạm sai làn.</summary>
    void GrantShield();
}

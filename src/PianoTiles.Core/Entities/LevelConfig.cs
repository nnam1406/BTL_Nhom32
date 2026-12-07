using PianoTiles.Core.Exceptions;

namespace PianoTiles.Core.Entities;

/// <summary>Cấu hình một màn chơi, nạp từ level_XX.json (không hard-code trong mã).</summary>
public sealed class LevelConfig
{
    public string LevelId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public GameMode Mode { get; init; } = GameMode.Classic;

    /// <summary>Số ô cần chạm để thắng (Classic). 0 = vô hạn (Arcade/Zen).</summary>
    public int TotalTiles { get; init; }

    /// <summary>Giới hạn thời gian (giây) cho Zen.</summary>
    public float TimeLimitSeconds { get; init; }

    public float BaseSpeed { get; init; } = 3f;
    public float SpeedStep { get; init; } = 0.05f;
    public float MaxSpeed { get; init; } = 8f;

    /// <summary>Cứ mỗi ComboStep ô đúng liên tiếp, hệ số điểm tăng thêm 1.</summary>
    public int ComboStep { get; init; } = 10;

    /// <summary>Xác suất sinh ô vàng (0..1).</summary>
    public double GoldenChance { get; init; }

    /// <summary>Xác suất sinh ô Chậm (0..1).</summary>
    public double SlowChance { get; init; }

    /// <summary>Xác suất sinh ô Khiên (0..1).</summary>
    public double ShieldChance { get; init; }

    /// <summary>
    /// Xác suất của các loại ô bổ sung theo định danh (ví dụ <c>{ "bomb": 0.05 }</c>). Thêm loại ô mới chỉ cần
    /// lớp mới + đăng ký tại điểm lắp ráp + một dòng ở đây, không sửa lớp cũ (OCP).
    /// </summary>
    public Dictionary<string, double>? ExtraTileChances { get; init; }

    /// <summary>Thời gian (giây) hiệu ứng Chậm kéo dài sau khi chạm ô Chậm.</summary>
    public float SlowSeconds { get; init; } = 3f;

    /// <summary>Hệ số nhân tốc độ khi đang Chậm, trong (0, 1]; ví dụ 0.5 = rơi chậm một nửa.</summary>
    public float SlowFactor { get; init; } = 0.5f;

    /// <summary>Mã bài nhạc/beatmap (songs/song_*.json). Rỗng = không dùng beatmap.</summary>
    public string? SongId { get; init; }

    public int? Seed { get; init; }

    /// <summary>Danh sách làn lặp vòng (nếu có thì dùng thay cho sinh ngẫu nhiên).</summary>
    public int[]? SpawnPattern { get; init; }

    /// <exception cref="InvalidLevelDataException">Dữ liệu màn chơi không hợp lệ.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(LevelId))
        {
            throw new InvalidLevelDataException("LevelId is required.");
        }

        if (BaseSpeed <= 0f)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: BaseSpeed must be > 0.");
        }

        if (MaxSpeed < BaseSpeed)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: MaxSpeed must be >= BaseSpeed.");
        }

        if (SpeedStep < 0f)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: SpeedStep must be >= 0.");
        }

        if (ComboStep <= 0)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: ComboStep must be > 0.");
        }

        if (GoldenChance < 0d || GoldenChance > 1d)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: GoldenChance must be within [0, 1].");
        }

        if (SlowChance < 0d || SlowChance > 1d || ShieldChance < 0d || ShieldChance > 1d)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: SlowChance/ShieldChance must be within [0, 1].");
        }

        double extraTotal = 0d;
        if (ExtraTileChances != null)
        {
            foreach ((string kind, double chance) in ExtraTileChances)
            {
                if (string.IsNullOrWhiteSpace(kind) || double.IsNaN(chance) || chance < 0d || chance > 1d)
                {
                    throw new InvalidLevelDataException($"Level {LevelId}: ExtraTileChances entry '{kind}' is invalid.");
                }

                extraTotal += chance;
            }
        }

        if (GoldenChance + SlowChance + ShieldChance + extraTotal > 1d)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: the sum of special tile chances must be <= 1.");
        }

        if (!float.IsFinite(SlowSeconds) || SlowSeconds <= 0f)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: SlowSeconds must be > 0.");
        }

        if (!float.IsFinite(SlowFactor) || SlowFactor <= 0f || SlowFactor > 1f)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: SlowFactor must be within (0, 1].");
        }

        if (TotalTiles < 0)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: TotalTiles must be >= 0.");
        }

        if (Mode == GameMode.Classic && TotalTiles <= 0)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: Classic mode needs TotalTiles > 0.");
        }

        if (Mode == GameMode.Zen && TimeLimitSeconds <= 0f)
        {
            throw new InvalidLevelDataException($"Level {LevelId}: Zen mode needs TimeLimitSeconds > 0.");
        }

        if (SpawnPattern != null)
        {
            foreach (int lane in SpawnPattern)
            {
                if (lane < 0 || lane >= Board.LaneCount)
                {
                    throw new InvalidLevelDataException($"Level {LevelId}: SpawnPattern lane {lane} is out of range.");
                }
            }
        }
    }
}

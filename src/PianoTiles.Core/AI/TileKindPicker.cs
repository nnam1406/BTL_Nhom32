using PianoTiles.Core.Entities;

namespace PianoTiles.Core.AI;

/// <summary>
/// Chọn loại ô theo xác suất (ô vàng, Chậm, Khiên, các loại ô bổ sung đăng ký thêm; còn lại là ô thường).
/// Dùng chung cho các Strategy để cân bằng độ khó nằm hoàn toàn trong dữ liệu level (Balancing Table), không nằm
/// trong mã. Loại ô mới chỉ cần khai báo xác suất trong <c>extraTileChances</c> của level JSON (OCP).
/// </summary>
public sealed class TileKindPicker
{
    private readonly Random _random;
    private readonly double _golden;
    private readonly double _slow;
    private readonly double _shield;
    private readonly (string Kind, double Chance)[] _extras;

    public TileKindPicker(
        Random random,
        double goldenChance,
        double slowChance,
        double shieldChance,
        IReadOnlyDictionary<string, double>? extraChances = null)
    {
        ArgumentNullException.ThrowIfNull(random);
        CheckChance(goldenChance, nameof(goldenChance));
        CheckChance(slowChance, nameof(slowChance));
        CheckChance(shieldChance, nameof(shieldChance));

        // Sắp xếp theo tên để kết quả không phụ thuộc thứ tự khai báo trong JSON (xác định với cùng seed).
        _extras = extraChances == null
            ? Array.Empty<(string, double)>()
            : extraChances.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => (pair.Key, pair.Value)).ToArray();

        double total = goldenChance + slowChance + shieldChance;
        foreach ((string kind, double chance) in _extras)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(kind);
            CheckChance(chance, nameof(extraChances));
            total += chance;
        }

        if (total > 1d)
        {
            throw new ArgumentOutOfRangeException(nameof(goldenChance), "The sum of all special tile chances must be <= 1.");
        }

        _random = random;
        _golden = goldenChance;
        _slow = slowChance;
        _shield = shieldChance;
    }

    /// <summary>Một lần tung xác suất, O(1). Đúng một lần gọi <see cref="Random.NextDouble"/>.</summary>
    public string Pick()
    {
        double roll = _random.NextDouble();
        if (roll < _golden)
        {
            return TileKinds.Golden;
        }

        if (roll < _golden + _slow)
        {
            return TileKinds.Slow;
        }

        double threshold = _golden + _slow + _shield;
        if (roll < threshold)
        {
            return TileKinds.Shield;
        }

        foreach ((string kind, double chance) in _extras)
        {
            threshold += chance;
            if (roll < threshold)
            {
                return kind;
            }
        }

        return TileKinds.Normal;
    }

    private static void CheckChance(double value, string name)
    {
        if (double.IsNaN(value) || value < 0d || value > 1d)
        {
            throw new ArgumentOutOfRangeException(name, value, "Must be within [0, 1].");
        }
    }
}

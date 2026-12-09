using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;

namespace PianoTiles.Core.AI;

/// <summary>
/// TT5 – Đồng bộ beatmap: làn của ô thứ i lấy từ beatmap của bài nhạc; khoảng cách giữa ô i-1 và ô i bằng độ dài
/// (số phách) của nốt i-1. Vì mọi ô cùng rơi với một tốc độ, thời gian giữa hai lần chạm tỉ lệ thuận với độ dài nốt
/// → người chơi "gõ" đúng nhịp bài hát. Mỗi lần sinh O(1); bài hết thì lặp vòng.
/// </summary>
public sealed class BeatmapSpawnStrategy : ISpawnStrategy
{
    private readonly Song _song;
    private readonly TileKindPicker _picker;

    public BeatmapSpawnStrategy(Song song, TileKindPicker picker)
    {
        ArgumentNullException.ThrowIfNull(song);
        ArgumentNullException.ThrowIfNull(picker);
        if (!song.HasBeatmap)
        {
            throw new ArgumentException($"Song '{song.Name}' has no beatmap (lanes).", nameof(song));
        }

        _song = song;
        _picker = picker;
    }

    public int Position { get; private set; }

    /// <summary>Ô đầu tiên không có "nốt trước" → khoảng cách mặc định 1 ô.</summary>
    public float NextGap => Position == 0 ? Tile.Size : _song.BeatsAt(Position - 1) * Tile.Size;

    public SpawnInfo Next()
    {
        int lane = _song.LaneAt(Position);
        Position++;
        return new SpawnInfo(lane, _picker.Pick());
    }

    public void Seek(int position)
    {
        if (position < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "Must be >= 0.");
        }

        Position = position;
    }
}

namespace PianoTiles.Core.Persistence;

/// <summary>Bảng Top điểm của một màn chơi (logic thuần, test được không cần I/O).</summary>
public sealed class HighScoreTable
{
    public const int MaxEntries = 10;

    private readonly List<HighScoreEntry> _entries = new();

    public HighScoreTable(IEnumerable<HighScoreEntry>? existing = null)
    {
        if (existing != null)
        {
            _entries.AddRange(existing);
            SortAndTrim();
        }
    }

    public IReadOnlyList<HighScoreEntry> Entries => _entries;

    /// <returns>true nếu mục mới nằm trong Top sau khi sắp xếp.</returns>
    public bool TryAdd(HighScoreEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.Score <= 0)
        {
            return false;
        }

        _entries.Add(entry);
        SortAndTrim();
        return _entries.Contains(entry);
    }

    private void SortAndTrim()
    {
        _entries.Sort((a, b) =>
        {
            int byScore = b.Score.CompareTo(a.Score);
            return byScore != 0 ? byScore : a.AchievedAt.CompareTo(b.AchievedAt);
        });

        if (_entries.Count > MaxEntries)
        {
            _entries.RemoveRange(MaxEntries, _entries.Count - MaxEntries);
        }
    }
}

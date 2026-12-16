using System.Drawing.Drawing2D;
using System.Globalization;
using PianoTiles.Core.Entities;

namespace PianoTiles.App.Views;

/// <summary>
/// Thẻ một màn chơi ở màn hình chọn màn: nhãn chế độ (Classic/Zen/Arcade), tên bài, độ khó, độ dài, kỷ lục của màn.
/// Bấm vào thẻ (sự kiện <see cref="Control.Click"/>) để chơi.
/// </summary>
internal sealed class LevelCard : Control
{
    private static readonly Font ModeFont = new("Segoe UI", 8.5f, FontStyle.Bold);
    private static readonly Font TitleFont = new("Segoe UI", 12.5f, FontStyle.Bold);
    private static readonly Font DetailFont = new("Segoe UI", 9f);
    private static readonly Font BestLabelFont = new("Segoe UI", 8f);
    private static readonly Font BestFont = new("Segoe UI", 13f, FontStyle.Bold);

    private readonly string _mode;
    private readonly Color _modeColor;
    private readonly string _title;
    private readonly string _detail;
    private readonly string _best;
    private bool _hover;

    /// <param name="level">Màn chơi.</param>
    /// <param name="bestScore">Kỷ lục của màn; null nếu chưa có.</param>
    public LevelCard(LevelConfig level, int? bestScore)
    {
        ArgumentNullException.ThrowIfNull(level);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        SetStyle(ControlStyles.Selectable, false);
        Size = new Size(360, 70);
        Margin = new Padding(0, 5, 0, 5);
        Cursor = Cursors.Hand;

        _mode = level.Mode.ToString().ToUpperInvariant();
        _modeColor = level.Mode switch
        {
            GameMode.Zen => Theme.Teal,
            GameMode.Arcade => Theme.Coral,
            _ => Theme.Accent
        };

        // Tên màn dạng "Classic Easy · Twinkle": phần sau "·" là tên bài, phần trước (bỏ tên chế độ) là độ khó.
        string[] parts = level.Name.Split('·', 2, StringSplitOptions.TrimEntries);
        _title = parts.Length == 2 ? parts[1] : level.Name;
        string difficulty = parts.Length == 2 ? StripMode(parts[0], level.Mode) : string.Empty;

        string length = level.Mode switch
        {
            GameMode.Classic => $"{level.TotalTiles} ô",
            GameMode.Zen => $"{level.TimeLimitSeconds.ToString("0", CultureInfo.InvariantCulture)} giây",
            _ => "vô hạn"
        };
        bool hasItems = level.GoldenChance > 0 || level.SlowChance > 0 || level.ShieldChance > 0;
        string title = _title;
        _detail = string.Join(" · ", new[] { difficulty, length, hasItems ? "có vật phẩm" : string.Empty }
            .Where(part => part.Length > 0 && !title.Contains(part, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)); // tránh lặp: Zen "30 giây", màn Item "có vật phẩm", Arcade "vô hạn"

        _best = bestScore?.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) ?? "—";
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.SurfaceBehind(this));

        var card = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
        using (GraphicsPath path = Theme.RoundedRect(card, 12f))
        using (var fill = new SolidBrush(_hover ? Theme.Lighten(Theme.Panel, 0.06f) : Theme.Panel))
        {
            g.FillPath(fill, path);
            if (_hover)
            {
                using var border = new Pen(_modeColor, 1.5f);
                g.DrawPath(border, path);
            }
        }

        const int padding = 14;
        const int bestWidth = 78;

        // Nhãn chế độ (viên thuốc nhỏ) + chi tiết cùng hàng.
        Size modeSize = TextRenderer.MeasureText(g, _mode, ModeFont, Size.Empty, TextFormatFlags.NoPadding);
        var pill = new RectangleF(padding, 11f, modeSize.Width + 12f, 18f);
        using (GraphicsPath pillPath = Theme.RoundedRect(pill, 9f))
        using (var pillBrush = new SolidBrush(Color.FromArgb(60, _modeColor)))
        {
            g.FillPath(pillBrush, pillPath);
        }

        TextRenderer.DrawText(g, _mode, ModeFont, Rectangle.Round(pill), Theme.Lighten(_modeColor, 0.35f),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var detailRect = new Rectangle((int)pill.Right + 8, 10, Width - (int)pill.Right - 8 - bestWidth - padding, 20);
        TextRenderer.DrawText(g, _detail, DetailFont, detailRect, Theme.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

        var titleRect = new Rectangle(padding, 34, Width - (2 * padding) - bestWidth, 26);
        TextRenderer.DrawText(g, _title, TitleFont, titleRect, Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

        // Kỷ lục ở bên phải.
        var bestLabel = new Rectangle(Width - padding - bestWidth, 12, bestWidth, 16);
        var bestValue = new Rectangle(Width - padding - bestWidth, 30, bestWidth, 26);
        TextRenderer.DrawText(g, "Kỷ lục", BestLabelFont, bestLabel, Theme.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, _best, BestFont, bestValue, _best == "—" ? Theme.Muted : Theme.Gold,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private static readonly Dictionary<string, string> DifficultyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Easy"] = "Dễ",
        ["Normal"] = "Vừa",
        ["Hard"] = "Khó",
        ["Item"] = "có vật phẩm"
    };

    /// <summary>"Classic Easy" → "Dễ"; phần không có trong bảng dịch giữ nguyên (ví dụ "30 giây").</summary>
    private static string StripMode(string text, GameMode mode)
    {
        string name = mode.ToString();
        string rest = text.StartsWith(name, StringComparison.OrdinalIgnoreCase) ? text[name.Length..].Trim() : text;
        return DifficultyNames.TryGetValue(rest, out string? vietnamese) ? vietnamese : rest;
    }

}

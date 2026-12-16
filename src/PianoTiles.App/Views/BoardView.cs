using System.Drawing.Drawing2D;
using PianoTiles.App.Input;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Rules;

namespace PianoTiles.App.Views;

/// <summary>
/// View thuần hiển thị: vẽ bàn chơi + HUD + hiệu ứng phản hồi (điểm bay lên, Chậm, Khiên) từ trạng thái của
/// <see cref="GameSession"/>. Không chứa luật chơi; chuột chỉ được chuyển thành lệnh qua <see cref="KeyboardInputProvider"/>.
/// View đăng ký sự kiện của Core (Observer) và huỷ đăng ký khi bị giải phóng để không rò rỉ event.
/// Giao diện: nền tối đồng bộ với menu, ô bo góc, ô đã chạm mờ đi, thanh tiến độ và huy hiệu combo ở HUD.
/// </summary>
internal sealed class BoardView : Control
{
    private const long PopupLifetimeMs = 750;
    private const float HudHeight = 78f;
    private const float TileInset = 3f;
    private const float TileRadius = 8f;

    private readonly GameSession _session;
    private readonly KeyboardInputProvider _input;
    private readonly Font _scoreFont = new("Segoe UI", 26f, FontStyle.Bold);
    private readonly Font _smallFont = new("Segoe UI", 10f, FontStyle.Bold);
    private readonly Font _tileFont = new("Segoe UI", 11f, FontStyle.Bold);
    private readonly Font _popupFont = new("Segoe UI", 20f, FontStyle.Bold);
    private readonly List<Popup> _popups = new();

    // Bút/chổi dùng lại mỗi khung hình (tránh cấp phát trong vòng vẽ).
    private readonly SolidBrush _normalBrush = new(Theme.TileNormal);
    private readonly SolidBrush _goldenBrush = new(Theme.TileGolden);
    private readonly SolidBrush _slowBrush = new(Theme.TileSlow);
    private readonly SolidBrush _shieldBrush = new(Theme.TileShield);
    private readonly SolidBrush _hitBrush = new(Color.FromArgb(38, Theme.TileNormal));
    private readonly SolidBrush _hudBrush = new(Color.FromArgb(215, Theme.Board));
    private readonly SolidBrush _trackBrush = new(Theme.LaneLine);
    private readonly SolidBrush _progressBrush = new(Theme.Accent);
    private readonly Pen _lanePen = new(Theme.LaneLine);
    private readonly Pen _dangerPen = new(Color.FromArgb(200, Theme.Danger), 3f);

    public BoardView(GameSession session, KeyboardInputProvider input)
    {
        _session = session;
        _input = input;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer,
            true);
        ResizeRedraw = true;
        BackColor = Theme.Board;

        _session.OnTileHit += OnTileHit;
        _session.OnEffect += OnEffect;
        _session.OnStateChanged += OnStateChanged;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || _session.State != GameState.Playing)
        {
            return;
        }

        int lane = Math.Clamp((int)(e.X / (Width / (float)Board.LaneCount)), 0, Board.LaneCount - 1);
        _input.EnqueueTap(lane);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(_session.SlowRemaining > 0f ? Theme.BoardSlow : Theme.Board);

        float laneWidth = Width / (float)Board.LaneCount;
        float unit = Height / _session.Board.Height;

        for (int i = 1; i < Board.LaneCount; i++)
        {
            g.DrawLine(_lanePen, i * laneWidth, 0f, i * laneWidth, Height);
        }

        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        foreach (Tile tile in _session.Board.ActiveTiles)
        {
            var rect = new RectangleF(
                (tile.Lane * laneWidth) + TileInset,
                (tile.Y * unit) + TileInset,
                laneWidth - (2f * TileInset),
                (unit * Tile.Size) - (2f * TileInset));
            using (GraphicsPath path = Theme.RoundedRect(rect, TileRadius))
            {
                g.FillPath(BrushFor(tile), path);
            }

            string label = LabelFor(tile);
            if (!tile.IsHit && label.Length > 0)
            {
                using var text = new SolidBrush(tile.Kind == TileKinds.Golden ? Theme.TileGoldenText : Color.White);
                g.DrawString(label, _tileFont, text, rect, center);
            }
        }

        g.DrawLine(_dangerPen, 0f, Height - 2f, Width, Height - 2f);

        DrawPopups(g, laneWidth, unit);
        DrawHud(g);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _session.OnTileHit -= OnTileHit;
            _session.OnEffect -= OnEffect;
            _session.OnStateChanged -= OnStateChanged;
            _scoreFont.Dispose();
            _smallFont.Dispose();
            _tileFont.Dispose();
            _popupFont.Dispose();
            _normalBrush.Dispose();
            _goldenBrush.Dispose();
            _slowBrush.Dispose();
            _shieldBrush.Dispose();
            _hitBrush.Dispose();
            _hudBrush.Dispose();
            _trackBrush.Dispose();
            _progressBrush.Dispose();
            _lanePen.Dispose();
            _dangerPen.Dispose();
        }

        base.Dispose(disposing);
    }

    // ---- Observer: sinh hiệu ứng thị giác từ sự kiện của Core ----

    private void OnTileHit(Tile tile, int points) =>
        _popups.Add(new Popup(tile.Lane, tile.Y, $"+{points}", Theme.Success, Environment.TickCount64));

    private void OnEffect(GameEffect effect)
    {
        (string text, Color color)? popup = effect switch
        {
            GameEffect.SlowStarted => ("CHẬM!", Theme.Lighten(Theme.TileSlow, 0.3f)),
            GameEffect.ShieldGained => ("KHIÊN!", Theme.Success),
            GameEffect.ShieldUsed => ("ĐÃ ĐỠ!", Theme.Gold),
            _ => null
        };

        if (popup is { } p)
        {
            _popups.Add(new Popup(1, _session.Board.Height / 2f, p.text, p.color, Environment.TickCount64, Span: 2));
        }
    }

    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Playing && _session.Elapsed == 0f)
        {
            _popups.Clear(); // Replay: không để sót hiệu ứng của ván trước
        }
    }

    private void DrawPopups(Graphics g, float laneWidth, float unit)
    {
        long now = Environment.TickCount64;
        _popups.RemoveAll(p => now - p.BornMs > PopupLifetimeMs);

        using var format = new StringFormat { Alignment = StringAlignment.Center };
        foreach (Popup popup in _popups)
        {
            float age = (now - popup.BornMs) / (float)PopupLifetimeMs;
            float rise = 1f - ((1f - age) * (1f - age)); // bay lên nhanh rồi chậm dần
            int alpha = Math.Clamp((int)(255f * (1f - (age * age))), 0, 255);
            using var brush = new SolidBrush(Color.FromArgb(alpha, popup.Color));
            float x = popup.Lane * laneWidth;
            float y = (popup.Y * unit) - (rise * 48f);
            g.DrawString(popup.Text, _popupFont, brush, new RectangleF(x, y, laneWidth * popup.Span, 40f), format);
        }
    }

    private Brush BrushFor(Tile tile)
    {
        if (tile.IsHit)
        {
            return _hitBrush;
        }

        return tile.Kind switch
        {
            TileKinds.Golden => _goldenBrush,
            TileKinds.Slow => _slowBrush,
            TileKinds.Shield => _shieldBrush,
            _ => _normalBrush
        };
    }

    private static string LabelFor(Tile tile) => tile.Kind switch
    {
        TileKinds.Golden => "x3",
        TileKinds.Slow => "CHẬM",
        TileKinds.Shield => "KHIÊN",
        _ => string.Empty
    };

    private void DrawHud(Graphics g)
    {
        // Dải nền mờ để chữ đọc được khi ô chạy qua phía trên.
        g.FillRectangle(_hudBrush, 0f, 0f, Width, HudHeight);

        // Thanh tiến độ: số ô (Classic) hoặc thời gian còn lại (Zen); Arcade không có đích nên không vẽ.
        if (Progress() is float progress)
        {
            var track = new RectangleF(12f, 8f, Width - 24f, 5f);
            using (GraphicsPath trackPath = Theme.RoundedRect(track, 2.5f))
            {
                g.FillPath(_trackBrush, trackPath);
            }

            if (progress > 0f)
            {
                var bar = track with { Width = Math.Max(track.Height, track.Width * progress) };
                using GraphicsPath barPath = Theme.RoundedRect(bar, 2.5f);
                g.FillPath(_progressBrush, barPath);
            }
        }

        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var left = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
        using var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        using var textBrush = new SolidBrush(Theme.Text);
        using var mutedBrush = new SolidBrush(Theme.Muted);
        using var effectBrush = new SolidBrush(Theme.Lighten(Theme.TileSlow, 0.35f));

        g.DrawString(_session.Score.ToString(), _scoreFont, textBrush, new RectangleF(0f, 16f, Width, 40f), center);
        g.DrawString(ProgressText(), _smallFont, mutedBrush, new RectangleF(12f, 22f, Width / 3f, 30f), left);
        DrawComboBadge(g);

        g.DrawString(EffectText(), _smallFont, effectBrush, new RectangleF(12f, 54f, Width / 2f, 20f), left);
        g.DrawString(
            $"Tốc độ {_session.EffectiveSpeed:0.0}",
            _smallFont,
            mutedBrush,
            new RectangleF(Width / 2f, 54f, (Width / 2f) - 12f, 20f),
            right);
    }

    /// <summary>Huy hiệu "x7" màu vàng ở góc phải khi đang có chuỗi combo (từ 2 trở lên).</summary>
    private void DrawComboBadge(Graphics g)
    {
        if (_session.Combo < 2)
        {
            return;
        }

        string text = $"x{_session.Combo}";
        SizeF size = g.MeasureString(text, _smallFont);
        var badge = new RectangleF(Width - 12f - size.Width - 14f, 25f, size.Width + 14f, 24f);
        using (GraphicsPath path = Theme.RoundedRect(badge, 12f))
        using (var fill = new SolidBrush(Theme.TileGolden))
        {
            g.FillPath(fill, path);
        }

        using var textBrush = new SolidBrush(Theme.TileGoldenText);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, _smallFont, textBrush, badge, format);
    }

    /// <summary>Tỉ lệ 0..1 cho thanh tiến độ; null khi chế độ không có đích (Arcade).</summary>
    private float? Progress()
    {
        LevelConfig level = _session.Level;
        return level.Mode switch
        {
            GameMode.Classic when level.TotalTiles > 0 => Math.Clamp(_session.TilesHit / (float)level.TotalTiles, 0f, 1f),
            GameMode.Zen when level.TimeLimitSeconds > 0f => Math.Clamp(1f - (_session.Elapsed / level.TimeLimitSeconds), 0f, 1f),
            _ => null
        };
    }

    private string EffectText()
    {
        string slow = _session.SlowRemaining > 0f ? $"Chậm {_session.SlowRemaining:0.0}s" : string.Empty;
        string shield = _session.ShieldCharges > 0 ? "Khiên" : string.Empty;
        return string.Join("  ·  ", new[] { slow, shield }.Where(text => text.Length > 0));
    }

    private string ProgressText()
    {
        LevelConfig level = _session.Level;
        return level.Mode switch
        {
            GameMode.Classic => $"{_session.TilesHit}/{level.TotalTiles}",
            GameMode.Zen => $"{Math.Max(0f, level.TimeLimitSeconds - _session.Elapsed):0.0}s",
            _ => $"{_session.TilesHit} ô"
        };
    }

    private sealed record Popup(int Lane, float Y, string Text, Color Color, long BornMs, int Span = 1);
}

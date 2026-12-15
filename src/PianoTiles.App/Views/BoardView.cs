using System.Drawing.Drawing2D;
using PianoTiles.App.Input;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Rules;

namespace PianoTiles.App.Views;

/// <summary>
/// View thuần hiển thị: vẽ bàn chơi + HUD + hiệu ứng phản hồi (điểm bay lên, Chậm, Khiên) từ trạng thái của
/// <see cref="GameSession"/>. Không chứa luật chơi; chuột chỉ được chuyển thành lệnh qua <see cref="KeyboardInputProvider"/>.
/// View đăng ký sự kiện của Core (Observer) và huỷ đăng ký khi bị giải phóng để không rò rỉ event.
/// </summary>
internal sealed class BoardView : Control
{
    private const long PopupLifetimeMs = 750;

    private readonly GameSession _session;
    private readonly KeyboardInputProvider _input;
    private readonly Font _scoreFont = new("Segoe UI", 26f, FontStyle.Bold);
    private readonly Font _smallFont = new("Segoe UI", 11f, FontStyle.Bold);
    private readonly Font _tileFont = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly List<Popup> _popups = new();

    public BoardView(GameSession session, KeyboardInputProvider input)
    {
        _session = session;
        _input = input;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer,
            true);
        ResizeRedraw = true;
        BackColor = Color.White;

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
        g.Clear(_session.SlowRemaining > 0f ? Color.AliceBlue : Color.White);

        float laneWidth = Width / (float)Board.LaneCount;
        float unit = Height / _session.Board.Height;

        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        foreach (Tile tile in _session.Board.ActiveTiles)
        {
            var rect = new RectangleF(
                (tile.Lane * laneWidth) + 1f,
                (tile.Y * unit) + 1f,
                laneWidth - 2f,
                (unit * Tile.Size) - 2f);
            g.FillRectangle(BrushFor(tile), rect);

            string label = LabelFor(tile);
            if (!tile.IsHit && label.Length > 0)
            {
                g.DrawString(label, _tileFont, Brushes.White, rect, center);
            }
        }

        using (var linePen = new Pen(Color.Gainsboro))
        {
            for (int i = 1; i < Board.LaneCount; i++)
            {
                g.DrawLine(linePen, i * laneWidth, 0f, i * laneWidth, Height);
            }
        }

        using (var dangerPen = new Pen(Theme.Danger, 3f))
        {
            g.DrawLine(dangerPen, 0f, Height - 2f, Width, Height - 2f);
        }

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
        }

        base.Dispose(disposing);
    }

    // ---- Observer: sinh hiệu ứng thị giác từ sự kiện của Core ----

    private void OnTileHit(Tile tile, int points) =>
        _popups.Add(new Popup(tile.Lane, tile.Y, $"+{points}", Color.DarkGreen, Environment.TickCount64));

    private void OnEffect(GameEffect effect)
    {
        (string text, Color color)? popup = effect switch
        {
            GameEffect.SlowStarted => ("CHẬM!", Color.SteelBlue),
            GameEffect.ShieldGained => ("KHIÊN!", Color.SeaGreen),
            GameEffect.ShieldUsed => ("ĐÃ ĐỠ!", Color.OrangeRed),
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

        foreach (Popup popup in _popups)
        {
            float age = (now - popup.BornMs) / (float)PopupLifetimeMs;
            int alpha = (int)(255f * (1f - age));
            using var brush = new SolidBrush(Color.FromArgb(Math.Clamp(alpha, 0, 255), popup.Color));
            using var format = new StringFormat { Alignment = StringAlignment.Center };
            float x = popup.Lane * laneWidth;
            float y = (popup.Y * unit) - (age * 40f);
            g.DrawString(popup.Text, _scoreFont, brush, new RectangleF(x, y, laneWidth * popup.Span, 46f), format);
        }
    }

    private static Brush BrushFor(Tile tile)
    {
        if (tile.IsHit)
        {
            return Brushes.LightGray;
        }

        return tile.Kind switch
        {
            TileKinds.Golden => Brushes.Goldenrod,
            TileKinds.Slow => Brushes.SteelBlue,
            TileKinds.Shield => Brushes.SeaGreen,
            _ => Brushes.Black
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
        using var band = new SolidBrush(Color.FromArgb(215, 255, 255, 255));
        g.FillRectangle(band, 0f, 0f, Width, 92f);

        using var center = new StringFormat { Alignment = StringAlignment.Center };
        using var left = new StringFormat { Alignment = StringAlignment.Near };
        using var right = new StringFormat { Alignment = StringAlignment.Far };

        g.DrawString(_session.Score.ToString(), _scoreFont, Brushes.Black, new RectangleF(0f, 6f, Width, 46f), center);
        g.DrawString(EffectText(), _smallFont, Brushes.SteelBlue, new RectangleF(10f, 8f, Width / 3f, 24f), left);
        g.DrawString(ProgressText(), _smallFont, Brushes.DimGray, new RectangleF(10f, 62f, Width / 2f, 24f), left);
        g.DrawString(
            $"Combo x{_session.Combo}   Tốc độ {_session.EffectiveSpeed:0.0}",
            _smallFont,
            Brushes.DimGray,
            new RectangleF(Width / 2f, 62f, (Width / 2f) - 10f, 24f),
            right);
    }

    private string EffectText()
    {
        string slow = _session.SlowRemaining > 0f ? $"Chậm {_session.SlowRemaining:0.0}s" : string.Empty;
        string shield = _session.ShieldCharges > 0 ? "Khiên" : string.Empty;
        return string.Join("  ", new[] { slow, shield }.Where(text => text.Length > 0));
    }

    private string ProgressText()
    {
        LevelConfig level = _session.Level;
        return level.Mode switch
        {
            GameMode.Classic => $"Ô: {_session.TilesHit}/{level.TotalTiles}",
            GameMode.Zen => $"Còn lại: {Math.Max(0f, level.TimeLimitSeconds - _session.Elapsed):0.0}s",
            _ => $"Ô: {_session.TilesHit}"
        };
    }

    /// <summary>Một dòng chữ bay lên rồi mờ dần (điểm, tên hiệu ứng).</summary>
    private sealed record Popup(int Lane, float Y, string Text, Color Color, long BornMs, int Span = 1);
}

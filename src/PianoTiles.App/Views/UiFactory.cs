using System.Drawing.Drawing2D;

namespace PianoTiles.App;

/// <summary>
/// Nút không nhận focus (phím Space/Enter không vô tình bấm nút khi đang chơi), phẳng, bo góc, tự vẽ:
/// sáng lên khi rê chuột, tối đi khi nhấn. Màu nền lấy từ <see cref="Control.BackColor"/> nên các nơi tạo nút
/// (UiFactory.CreateButton với màu riêng) không phải đổi gì.
/// </summary>
internal sealed class GameButton : Button
{
    private const float CornerRadius = 10f;
    private bool _hover;
    private bool _pressed;

    public GameButton()
    {
        SetStyle(ControlStyles.Selectable, false);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        TabStop = false;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Theme.Accent;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        Size = new Size(240, 44);
        Cursor = Cursors.Hand;
        Margin = new Padding(0, 6, 0, 6);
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
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        if (mevent.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }

        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        Graphics g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.SurfaceBehind(this));

        Color fill = !Enabled ? Theme.Darken(BackColor, 0.35f)
            : _pressed ? Theme.Darken(BackColor, 0.15f)
            : _hover ? Theme.Lighten(BackColor, 0.12f)
            : BackColor;

        using (GraphicsPath path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), CornerRadius))
        using (var brush = new SolidBrush(fill))
        {
            g.FillPath(brush, path);
        }

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            ClientRectangle,
            Enabled ? ForeColor : Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Hàm dựng control dùng chung cho các scene (giữ giao diện nhất quán).</summary>
internal static class UiFactory
{
    public static GameButton CreateButton(string text, EventHandler onClick, Color? color = null)
    {
        var button = new GameButton { Text = text };
        if (color.HasValue)
        {
            button.BackColor = color.Value;
        }

        button.Click += onClick;
        return button;
    }

    public static Label CreateLabel(string text, float size, FontStyle style = FontStyle.Regular, Color? color = null)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Font = new Font("Segoe UI", size, style),
            ForeColor = color ?? Theme.Text,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(0, 4, 0, 4)
        };
    }

    /// <summary>Cột một chiều, tự co giãn theo nội dung; mỗi control được căn giữa theo chiều ngang.</summary>
    public static TableLayoutPanel CreateColumn()
    {
        var column = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = Color.Transparent
        };
        column.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        return column;
    }

    public static void AddCentered(this TableLayoutPanel column, Control control)
    {
        control.Anchor = AnchorStyles.None;
        column.Controls.Add(control);
    }
}

using System.Drawing.Drawing2D;

namespace PianoTiles.App;

/// <summary>Bảng màu và tiện ích vẽ dùng chung cho mọi màn hình (menu và bàn chơi cùng một phong cách tối).</summary>
internal static class Theme
{
    // ---- Khung ứng dụng ----
    public static readonly Color Back = Color.FromArgb(18, 22, 34);
    public static readonly Color Panel = Color.FromArgb(30, 36, 54);
    public static readonly Color Accent = Color.FromArgb(0, 150, 230);
    public static readonly Color Danger = Color.FromArgb(214, 69, 65);
    public static readonly Color Gold = Color.FromArgb(255, 193, 7);
    public static readonly Color Text = Color.WhiteSmoke;
    public static readonly Color Muted = Color.FromArgb(160, 170, 190);
    public static readonly Color Success = Color.FromArgb(126, 224, 160);
    public static readonly Color Teal = Color.FromArgb(29, 158, 117);
    public static readonly Color Coral = Color.FromArgb(216, 90, 48);

    // ---- Bàn chơi ----
    public static readonly Color Board = Color.FromArgb(18, 22, 31);
    public static readonly Color BoardSlow = Color.FromArgb(16, 32, 52);   // đang hiệu lực ô Chậm
    public static readonly Color LaneLine = Color.FromArgb(35, 42, 58);
    public static readonly Color TileNormal = Color.FromArgb(244, 246, 251);
    public static readonly Color TileGolden = Color.FromArgb(242, 185, 43);
    public static readonly Color TileGoldenText = Color.FromArgb(90, 61, 0);
    public static readonly Color TileSlow = Color.FromArgb(58, 141, 222);
    public static readonly Color TileShield = Color.FromArgb(29, 158, 117);

    /// <summary>Pha <paramref name="color"/> với trắng theo tỉ lệ <paramref name="amount"/> (0..1).</summary>
    public static Color Lighten(Color color, float amount) =>
        Color.FromArgb(color.A, Mix(color.R, 255, amount), Mix(color.G, 255, amount), Mix(color.B, 255, amount));

    /// <summary>Pha <paramref name="color"/> với đen theo tỉ lệ <paramref name="amount"/> (0..1).</summary>
    public static Color Darken(Color color, float amount) =>
        Color.FromArgb(color.A, Mix(color.R, 0, amount), Mix(color.G, 0, amount), Mix(color.B, 0, amount));

    /// <summary>Hình chữ nhật bo góc (bán kính tự thu nhỏ nếu hình quá bé). Người gọi phải Dispose.</summary>
    public static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float diameter = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        if (diameter < 1f)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.X, rect.Y, diameter, diameter, 180f, 90f);
        path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270f, 90f);
        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0f, 90f);
        path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90f, 90f);
        path.CloseFigure();
        return path;
    }

    /// <summary>Màu nền thật phía sau một control (bỏ qua các lớp trong suốt) để tô góc bo cho khớp.</summary>
    public static Color SurfaceBehind(Control control)
    {
        for (Control? parent = control.Parent; parent != null; parent = parent.Parent)
        {
            if (parent.BackColor.A == 255)
            {
                return parent.BackColor;
            }
        }

        return Back;
    }

    private static int Mix(int from, int to, float amount) =>
        (int)Math.Round(from + ((to - from) * Math.Clamp(amount, 0f, 1f)));
}

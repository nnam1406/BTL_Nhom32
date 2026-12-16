using System.Drawing.Drawing2D;

namespace PianoTiles.App.Views;

/// <summary>Biểu tượng nhỏ ở menu chính: 4 làn với các ô so le, cùng kiểu vẽ với bàn chơi.</summary>
internal sealed class TilesLogo : Control
{
    private static readonly float[] TileTops = { 0.45f, 0.05f, 0.30f, 0.0f }; // vị trí ô theo tỉ lệ chiều cao

    public TilesLogo()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        SetStyle(ControlStyles.Selectable, false);
        Size = new Size(132, 76);
        Margin = new Padding(0, 0, 0, 8);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.SurfaceBehind(this));

        const int lanes = 4;
        const float gap = 6f;
        float laneWidth = (Width - (gap * (lanes - 1))) / lanes;
        float tileHeight = Height * 0.55f;

        for (int lane = 0; lane < lanes; lane++)
        {
            float x = lane * (laneWidth + gap);
            var rect = new RectangleF(x, TileTops[lane] * Height, laneWidth, tileHeight);
            Color color = lane == 3 ? Theme.TileGolden : Theme.TileNormal;
            using GraphicsPath path = Theme.RoundedRect(rect, 6f);
            using var brush = new SolidBrush(color);
            g.FillPath(brush, path);
        }
    }
}

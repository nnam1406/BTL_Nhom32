namespace PianoTiles.App;

/// <summary>Nút không nhận focus: phím Space/Enter không vô tình bấm nút khi đang chơi.</summary>
internal sealed class GameButton : Button
{
    public GameButton()
    {
        SetStyle(ControlStyles.Selectable, false);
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

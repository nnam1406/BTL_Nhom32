using System.Diagnostics;
using PianoTiles.App.Views;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;

namespace PianoTiles.App.Scenes;

/// <summary>
/// UC1 (bước giữa): nhập tên người chơi sau khi chọn màn, trước khi vào ván. Tên lần trước được điền sẵn;
/// Enter = bắt đầu, Esc = quay lại chọn màn. Tên được lưu vào config.json và dùng khi ghi bảng điểm cao.
/// </summary>
internal sealed class NameEntryScene : SceneBase
{
    private const int MaxNameLength = 16;

    private readonly LevelConfig _level;
    private readonly TextBox _name;
    private readonly Label _error;

    public NameEntryScene(AppServices services, SceneManager scenes, LevelConfig level) : base(services, scenes)
    {
        _level = level ?? throw new ArgumentNullException(nameof(level));

        var levelCard = new LevelCard(level, LevelSelectScene.BestScoreOf(Services, level.LevelId))
        {
            Cursor = Cursors.Default // chỉ để nhắc màn đã chọn, không bấm được
        };

        TableLayoutPanel form = UiFactory.CreateColumn();
        form.BackColor = Theme.Panel;
        form.AddCentered(UiFactory.CreateLabel("Tên người chơi", 10f, FontStyle.Regular, Theme.Muted));
        _name = new TextBox
        {
            Width = Theme.Px(300),
            MaxLength = MaxNameLength,
            Text = Services.Config.PlayerName,
            Font = Theme.MakeFont(14f),
            BackColor = Theme.Back,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = HorizontalAlignment.Center,
            // Cửa sổ tắt IME để không mất phím khi chơi; riêng ô này bật lại để gõ được tên có dấu bằng bộ gõ của Windows.
            ImeMode = ImeMode.On,
            Margin = new Padding(0, Theme.Px(2), 0, Theme.Px(4))
        };
        form.AddCentered(_name);
        _error = UiFactory.CreateLabel(string.Empty, 9.5f, FontStyle.Regular, Theme.Lighten(Theme.Danger, 0.25f));
        _error.BackColor = Theme.Panel;
        _name.TextChanged += (_, _) => _error.Text = string.Empty; // gõ lại thì ẩn lỗi
        form.AddCentered(_error);
        form.AddCentered(UiFactory.CreateLabel("Enter để bắt đầu · Esc để quay lại", 9f, FontStyle.Italic, Theme.Muted));

        var card = new CardPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, Theme.Px(10), 0, Theme.Px(12))
        };
        form.Location = new Point(card.Padding.Left, card.Padding.Top);
        card.Controls.Add(form);

        TableLayoutPanel column = UiFactory.CreateColumn();
        column.AddCentered(new GradientTitle("NHẬP TÊN", 22f, Theme.Accent, Theme.TitleEnd));
        column.AddCentered(UiFactory.CreateSpacer(10f));
        column.AddCentered(levelCard);
        column.AddCentered(card);
        column.AddCentered(UiFactory.CreateButton("Bắt đầu", (_, _) => StartGame()));
        column.AddCentered(UiFactory.CreateSecondaryButton("Quay lại", (_, _) => Back()));

        Controls.Add(column);
        KeepCentered(column);
    }

    public override void Activate()
    {
        // Đặt con trỏ vào ô tên và bôi đen tên cũ để gõ đè ngay.
        BeginInvoke(() =>
        {
            _name.Focus();
            _name.SelectAll();
        });
    }

    public override void HandleKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true; // không để ô nhập phát tiếng "ding"
            StartGame();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            Back();
        }
    }

    private void StartGame()
    {
        string name = _name.Text.Trim();
        if (name.Length == 0)
        {
            _error.Text = "Nhập tên trước khi chơi";
            _name.Focus();
            return;
        }

        Services.Config.PlayerName = name;
        try
        {
            Services.SaveConfig(); // nhớ tên cho lần sau
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Không lưu được tên vào config.json: {ex.Message}"); // vẫn cho chơi, tên dùng trong phiên này
        }

        try
        {
            Scenes.Show(new GameScene(Services, Scenes, _level, null));
        }
        catch (InvalidSongDataException ex)
        {
            MessageBox.Show($"Không nạp được bài nhạc của màn này:\n{ex.Message}", "Lỗi dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void Back() => Scenes.Show(new LevelSelectScene(Services, Scenes));
}

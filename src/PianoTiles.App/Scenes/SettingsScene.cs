namespace PianoTiles.App.Scenes;

/// <summary>UC6: cài đặt âm thanh (ghi vào Assets/config.json). Tên người chơi nhập ở NameEntryScene trước khi vào màn.</summary>
internal sealed class SettingsScene : SceneBase
{
    private readonly CheckBox _sound;
    private readonly CheckBox _music;
    private readonly TrackBar _volume;

    public SettingsScene(AppServices services, SceneManager scenes) : base(services, scenes)
    {
        // Nội dung cài đặt nằm trong một thẻ bo góc; tiêu đề và nút nằm ngoài thẻ, trên nền menu.
        TableLayoutPanel form = UiFactory.CreateColumn();
        form.BackColor = Theme.Panel;

        // Tên người chơi được nhập ở bước trước khi vào màn (NameEntryScene), không còn ở đây.
        _sound = CreateCheckBox("Bật hiệu ứng âm thanh (SFX)", Services.Config.SoundEnabled);
        form.AddCentered(_sound);
        _music = CreateCheckBox("Bật nhạc nền (BGM)", Services.Config.MusicEnabled);
        form.AddCentered(_music);

        form.AddCentered(UiFactory.CreateLabel("Âm lượng", 10f, FontStyle.Regular, Theme.Muted));
        _volume = new TrackBar
        {
            Minimum = 0,
            Maximum = 100,
            TickFrequency = 10,
            Width = Theme.Px(270),
            BackColor = Theme.Panel,
            Value = Math.Clamp((int)Math.Round(Services.Config.Volume * 100f), 0, 100)
        };
        form.AddCentered(_volume);

        form.AddCentered(UiFactory.CreateLabel(
            $"Phím: {string.Join(" ", Services.Config.LaneKeys)} · Tạm dừng: {Services.Config.PauseKey}\n(sửa trong Assets/config.json)",
            9f,
            FontStyle.Italic,
            Theme.Muted));

        var card = new CardPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, Theme.Px(8), 0, Theme.Px(12))
        };
        form.Location = new Point(card.Padding.Left, card.Padding.Top);
        card.Controls.Add(form);

        TableLayoutPanel column = UiFactory.CreateColumn();
        column.AddCentered(new GradientTitle("CÀI ĐẶT", 22f, Theme.Accent, Theme.TitleEnd));
        column.AddCentered(card);
        column.AddCentered(UiFactory.CreateButton("Lưu", (_, _) => Save()));
        column.AddCentered(UiFactory.CreateSecondaryButton("Quay lại", (_, _) => Scenes.Show(new MainMenuScene(Services, Scenes))));

        Controls.Add(column);
        KeepCentered(column);
    }

    private static CheckBox CreateCheckBox(string text, bool isChecked) => new()
    {
        Text = text,
        AutoSize = true,
        Checked = isChecked,
        Font = Theme.MakeFont(11f),
        ForeColor = Theme.Text,
        BackColor = Theme.Panel,
        Cursor = Cursors.Hand,
        Margin = new Padding(0, Theme.Px(4), 0, Theme.Px(4))
    };

    private void Save()
    {
        Services.Config.SoundEnabled = _sound.Checked;
        Services.Config.MusicEnabled = _music.Checked;
        Services.Config.Volume = _volume.Value / 100f;

        try
        {
            Services.SaveConfig();
            MessageBox.Show("Đã lưu cài đặt.", "Cài đặt", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Không thể lưu cài đặt:\n{ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

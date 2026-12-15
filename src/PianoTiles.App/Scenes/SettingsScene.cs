namespace PianoTiles.App.Scenes;

/// <summary>UC6: cài đặt âm thanh và tên người chơi (ghi vào Assets/config.json).</summary>
internal sealed class SettingsScene : SceneBase
{
    private readonly CheckBox _sound;
    private readonly CheckBox _music;
    private readonly TrackBar _volume;
    private readonly TextBox _name;

    public SettingsScene(AppServices services, SceneManager scenes) : base(services, scenes)
    {
        TableLayoutPanel column = UiFactory.CreateColumn();
        column.AddCentered(UiFactory.CreateLabel("CÀI ĐẶT", 20f, FontStyle.Bold, Theme.Accent));
        column.AddCentered(new Label { AutoSize = false, Height = 12, Width = 10 });

        column.AddCentered(UiFactory.CreateLabel("Tên người chơi", 10f, FontStyle.Regular, Theme.Muted));
        _name = new TextBox { Width = 240, MaxLength = 16, Text = Services.Config.PlayerName };
        column.AddCentered(_name);

        _sound = new CheckBox
        {
            Text = "Bật hiệu ứng âm thanh (SFX)",
            AutoSize = true,
            Checked = Services.Config.SoundEnabled,
            ForeColor = Theme.Text,
            Margin = new Padding(0, 14, 0, 6)
        };
        column.AddCentered(_sound);

        _music = new CheckBox
        {
            Text = "Bật nhạc nền (BGM)",
            AutoSize = true,
            Checked = Services.Config.MusicEnabled,
            ForeColor = Theme.Text,
            Margin = new Padding(0, 0, 0, 6)
        };
        column.AddCentered(_music);

        column.AddCentered(UiFactory.CreateLabel("Âm lượng", 10f, FontStyle.Regular, Theme.Muted));
        _volume = new TrackBar
        {
            Minimum = 0,
            Maximum = 100,
            TickFrequency = 10,
            Width = 240,
            Value = Math.Clamp((int)Math.Round(Services.Config.Volume * 100f), 0, 100)
        };
        column.AddCentered(_volume);

        column.AddCentered(UiFactory.CreateLabel(
            $"Phím: {string.Join(" ", Services.Config.LaneKeys)} · Tạm dừng: {Services.Config.PauseKey}\n(sửa trong Assets/config.json)",
            9f,
            FontStyle.Italic,
            Theme.Muted));

        column.AddCentered(UiFactory.CreateButton("Lưu", (_, _) => Save()));
        column.AddCentered(UiFactory.CreateButton("Quay lại", (_, _) => Scenes.Show(new MainMenuScene(Services, Scenes)), Theme.Panel));

        Controls.Add(column);
        KeepCentered(column);
    }

    private void Save()
    {
        Services.Config.PlayerName = _name.Text.Trim();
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

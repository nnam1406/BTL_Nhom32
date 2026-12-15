using PianoTiles.Core.Exceptions;

namespace PianoTiles.App.Scenes;

/// <summary>UC1 Chơi mới · UC4 Tải · UC5 Bảng điểm cao · UC6 Cài đặt.</summary>
internal sealed class MainMenuScene : SceneBase
{
    private const string SaveSlot = "1";

    public MainMenuScene(AppServices services, SceneManager scenes) : base(services, scenes)
    {
        TableLayoutPanel column = UiFactory.CreateColumn();
        column.AddCentered(UiFactory.CreateLabel("PIANO TILES", 30f, FontStyle.Bold, Theme.Accent));
        column.AddCentered(UiFactory.CreateLabel("MI4090 · Lập trình hướng đối tượng", 10f, FontStyle.Italic, Theme.Muted));
        column.AddCentered(new Label { AutoSize = false, Height = 28, Width = 10 });
        column.AddCentered(UiFactory.CreateButton("Chơi mới", (_, _) => Scenes.Show(new LevelSelectScene(Services, Scenes))));
        column.AddCentered(UiFactory.CreateButton("Tiếp tục (Tải slot 1)", (_, _) => ContinueGame()));
        column.AddCentered(UiFactory.CreateButton("Bảng điểm cao", (_, _) => Scenes.Show(new HighScoreScene(Services, Scenes))));
        column.AddCentered(UiFactory.CreateButton("Cài đặt", (_, _) => Scenes.Show(new SettingsScene(Services, Scenes))));
        column.AddCentered(UiFactory.CreateButton("Thoát", (_, _) => FindForm()?.Close(), Theme.Danger));

        Controls.Add(column);
        KeepCentered(column);
    }

    private void ContinueGame()
    {
        try
        {
            if (!Services.Saves.Exists(SaveSlot))
            {
                MessageBox.Show("Chưa có tiến trình nào được lưu.", "Tiếp tục", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var state = Services.Saves.Load(SaveSlot);
            var level = Services.Levels.Load(state.LevelId);
            Scenes.Show(new GameScene(Services, Scenes, level, state));
        }
        catch (Exception ex) when (ex is SaveCorruptedException or InvalidLevelDataException or InvalidSongDataException or IOException)
        {
            MessageBox.Show($"Không thể tải tiến trình:\n{ex.Message}", "Lỗi tải", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

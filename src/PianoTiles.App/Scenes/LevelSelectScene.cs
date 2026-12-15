using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;

namespace PianoTiles.App.Scenes;

/// <summary>UC1: chọn màn/chế độ (danh sách đọc từ level_XX.json, không hard-code).</summary>
internal sealed class LevelSelectScene : SceneBase
{
    public LevelSelectScene(AppServices services, SceneManager scenes) : base(services, scenes)
    {
        TableLayoutPanel column = UiFactory.CreateColumn();
        column.AddCentered(UiFactory.CreateLabel("CHỌN MÀN CHƠI", 20f, FontStyle.Bold, Theme.Accent));
        column.AddCentered(new Label { AutoSize = false, Height = 12, Width = 10 });

        try
        {
            foreach (LevelConfig level in Services.Levels.LoadAll())
            {
                LevelConfig captured = level;
                GameButton button = UiFactory.CreateButton($"{captured.Name}", (_, _) => Play(captured));
                button.Width = 360; // tên màn có kèm tên bài nhạc nên dài hơn nút mặc định
                column.AddCentered(button);
            }
        }
        catch (InvalidLevelDataException ex)
        {
            column.AddCentered(UiFactory.CreateLabel("Không nạp được màn chơi:", 11f, FontStyle.Bold, Theme.Danger));
            column.AddCentered(new Label
            {
                Text = ex.Message,
                AutoSize = false,
                Width = 340,
                Height = 90,
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.TopCenter
            });
        }

        column.AddCentered(UiFactory.CreateButton("Quay lại", (_, _) => Scenes.Show(new MainMenuScene(Services, Scenes)), Theme.Panel));

        Controls.Add(column);
        KeepCentered(column);
    }

    private void Play(LevelConfig level)
    {
        try
        {
            Scenes.Show(new GameScene(Services, Scenes, level, null));
        }
        catch (InvalidSongDataException ex)
        {
            MessageBox.Show($"Không nạp được bài nhạc của màn này:\n{ex.Message}", "Lỗi dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

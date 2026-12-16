using PianoTiles.App.Views;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Persistence;

namespace PianoTiles.App.Scenes;

/// <summary>UC1: chọn màn/chế độ (danh sách đọc từ level_XX.json, không hard-code).</summary>
internal sealed class LevelSelectScene : SceneBase
{
    public LevelSelectScene(AppServices services, SceneManager scenes) : base(services, scenes)
    {
        TableLayoutPanel column = UiFactory.CreateColumn();
        column.AddCentered(new GradientTitle("CHỌN MÀN CHƠI", 22f, Theme.Accent, Theme.TitleEnd));
        column.AddCentered(UiFactory.CreateSpacer(14f));

        try
        {
            foreach (LevelConfig level in Services.Levels.LoadAll())
            {
                LevelConfig captured = level;
                var card = new LevelCard(captured, BestScoreOf(Services, captured.LevelId));
                card.Click += (_, _) => Play(captured);
                column.AddCentered(card);
            }
        }
        catch (InvalidLevelDataException ex)
        {
            column.AddCentered(UiFactory.CreateLabel("Không nạp được màn chơi:", 11f, FontStyle.Bold, Theme.Danger));
            column.AddCentered(new Label
            {
                Text = ex.Message,
                AutoSize = false,
                Width = Theme.Px(340),
                Height = Theme.Px(90),
                BackColor = Color.Transparent,
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.TopCenter
            });
        }

        column.AddCentered(UiFactory.CreateSpacer(8f));
        column.AddCentered(UiFactory.CreateSecondaryButton("Quay lại", (_, _) => Scenes.Show(new MainMenuScene(Services, Scenes))));

        Controls.Add(column);
        KeepCentered(column);
    }

    /// <summary>Kỷ lục của màn; bảng điểm hỏng hoặc chưa có thì không hiện (null), không chặn việc chọn màn.</summary>
    internal static int? BestScoreOf(AppServices services, string levelId)
    {
        try
        {
            IReadOnlyList<HighScoreEntry> top = services.HighScores.GetTop(levelId);
            return top.Count > 0 ? top.Max(entry => entry.Score) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SaveCorruptedException or System.Text.Json.JsonException)
        {
            return null;
        }
    }

    /// <summary>Chọn màn → bước nhập tên → vào ván (lỗi bài nhạc được báo ở bước nhập tên).</summary>
    private void Play(LevelConfig level) => Scenes.Show(new NameEntryScene(Services, Scenes, level));
}

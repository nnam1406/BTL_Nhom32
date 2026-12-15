using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Persistence;

namespace PianoTiles.App.Scenes;

/// <summary>UC5: bảng điểm cao (Top 10 mỗi màn).</summary>
internal sealed class HighScoreScene : SceneBase
{
    public HighScoreScene(AppServices services, SceneManager scenes) : base(services, scenes)
    {
        // Docking: control Fill phải được thêm TRƯỚC các control Top/Bottom.
        var list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            BackColor = Theme.Panel,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.None
        };
        list.Columns.Add("Màn", 110);
        list.Columns.Add("#", 30);
        list.Columns.Add("Tên", 90);
        list.Columns.Add("Điểm", 60);
        list.Columns.Add("Ô", 40);
        list.Columns.Add("Ngày", 90);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = Theme.Back };
        GameButton back = UiFactory.CreateButton("Quay lại", (_, _) => Scenes.Show(new MainMenuScene(Services, Scenes)), Theme.Panel);
        back.Location = new Point(90, 10);
        bottom.Controls.Add(back);

        Label title = UiFactory.CreateLabel("BẢNG ĐIỂM CAO", 20f, FontStyle.Bold, Theme.Accent);
        var top = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Theme.Back };
        title.Location = new Point(90, 14);
        top.Controls.Add(title);

        Controls.Add(list);
        Controls.Add(bottom);
        Controls.Add(top);

        Populate(list);
    }

    private void Populate(ListView list)
    {
        try
        {
            foreach (LevelConfig level in Services.Levels.LoadAll())
            {
                int rank = 1;
                foreach (HighScoreEntry entry in Services.HighScores.GetTop(level.LevelId))
                {
                    list.Items.Add(new ListViewItem(new[]
                    {
                        level.Name,
                        rank.ToString(),
                        entry.Name,
                        entry.Score.ToString(),
                        entry.TilesHit.ToString(),
                        entry.AchievedAt.ToString("dd/MM/yyyy")
                    }));
                    rank++;
                }
            }

            if (list.Items.Count == 0)
            {
                list.Items.Add(new ListViewItem(new[] { "(Chưa có điểm nào)", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty }));
            }
        }
        catch (InvalidLevelDataException ex)
        {
            list.Items.Add(new ListViewItem(new[] { "Lỗi: " + ex.Message, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty }));
        }
    }
}

using System.Diagnostics;
using PianoTiles.App.Input;
using PianoTiles.App.Views;
using PianoTiles.Core.Entities;
using PianoTiles.Core.Exceptions;
using PianoTiles.Core.Persistence;
using PianoTiles.Core.Rules;

namespace PianoTiles.App.Scenes;

/// <summary>
/// UC2 Chạm ô · UC3 Tạm dừng · UC4 Lưu · kết quả thắng/thua. Scene này chỉ GHÉP NỐI:
/// nhận sự kiện từ GameSession (Observer), đẩy phím/chuột vào GameLoop, vẽ bằng BoardView.
/// </summary>
internal sealed class GameScene : SceneBase
{
    private const string SaveSlot = "1";

    private readonly LevelConfig _level;
    private readonly GameStateDto? _resumeState;
    private readonly GameSession _session;
    private readonly KeyboardInputProvider _input;
    private readonly GameLoop _loop;
    private readonly BoardView _view;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private readonly Stopwatch _clock = new();
    private readonly SongHarmony _harmony;
    private int _lastBarId = -1;
    private bool _typingToolWarned;

    private readonly TableLayoutPanel _overlay;
    private readonly Label _title;
    private readonly Label _info;
    private readonly GameButton _startButton;
    private readonly GameButton _resumeButton;
    private readonly GameButton _saveButton;
    private readonly GameButton _restartButton;
    private readonly GameButton _menuButton;

    public GameScene(AppServices services, SceneManager scenes, LevelConfig level, GameStateDto? resumeState)
        : base(services, scenes)
    {
        _level = level;
        _resumeState = resumeState;

        _session = Services.CreateSession(level);
        _harmony = new SongHarmony(_session.Song);
        _input = new KeyboardInputProvider(KeyBindings.LaneKeys(Services.Config), KeyBindings.PauseKey(Services.Config));
        _loop = new GameLoop(_session, _input);

        _view = new BoardView(_session, _input) { Dock = DockStyle.Fill };

        _overlay = UiFactory.CreateColumn();
        _overlay.BackColor = Theme.Panel;
        _overlay.Padding = new Padding(Theme.Px(24));
        _title = UiFactory.CreateLabel(string.Empty, 22f, FontStyle.Bold, Theme.Gold);
        _info = new Label
        {
            AutoSize = false,
            Width = Theme.Px(300),
            Height = Theme.Px(150),
            Font = Theme.MakeFont(11f),
            ForeColor = Theme.Text,
            TextAlign = ContentAlignment.TopCenter
        };
        _startButton = UiFactory.CreateButton("Bắt đầu (Space)", (_, _) => _session.Start());
        _resumeButton = UiFactory.CreateButton("Tiếp tục", (_, _) => _session.Resume());
        _saveButton = UiFactory.CreateButton("Lưu (slot 1)", (_, _) => SaveGame());
        _restartButton = UiFactory.CreateButton("Chơi lại", (_, _) => _session.Start());
        _menuButton = UiFactory.CreateButton("Về menu", (_, _) => Scenes.Show(new MainMenuScene(Services, Scenes)), Theme.Danger);

        _overlay.AddCentered(_title);
        _overlay.AddCentered(_info);
        _overlay.AddCentered(_startButton);
        _overlay.AddCentered(_resumeButton);
        _overlay.AddCentered(_saveButton);
        _overlay.AddCentered(_restartButton);
        _overlay.AddCentered(_menuButton);

        Controls.Add(_view);
        Controls.Add(_overlay);
        _overlay.BringToFront();
        KeepCentered(_overlay);

        _session.OnTileHit += OnTileHit;
        _session.OnEffect += OnEffect;
        _session.OnStateChanged += OnStateChanged;
        _session.OnGameEnded += OnGameEnded;
        _timer.Tick += OnTick;
    }

    public override void Activate()
    {
        if (_resumeState != null)
        {
            try
            {
                _session.Restore(_resumeState);
            }
            catch (SaveCorruptedException ex)
            {
                MessageBox.Show($"Tệp lưu không hợp lệ:\n{ex.Message}", "Lỗi tải", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Scenes.Show(new MainMenuScene(Services, Scenes));
                return;
            }
        }

        Services.Audio.PrepareNotes(_session.Song.Notes);
        Services.Audio.PrepareMusic(_harmony);
        ApplyOverlay(_session.State);
        _clock.Restart();
        _timer.Start();
    }

    public override void Deactivate()
    {
        _timer.Stop();
        Services.Audio.StopMusic();
    }

    /// <summary>Bàn chơi phủ kín scene nên không cần ảnh nền menu.</summary>
    protected override bool ShowsBackdrop => false;

    public override void HandleKeyDown(KeyEventArgs e)
    {
        if (_session.State == GameState.Menu && e.KeyCode == Keys.Space)
        {
            _session.Start();
            return;
        }

        if (IsTypingToolKey(e.KeyCode))
        {
            WarnTypingTool();
            return;
        }

        _input.HandleKeyDown(e.KeyCode);
    }

    public override void HandleKeyUp(KeyEventArgs e) => _input.HandleKeyUp(e.KeyCode);

    public override void ReleaseAllKeys() => _input.ReleaseAll();

    /// <summary>
    /// Dấu hiệu bộ gõ tiếng Việt đang "nuốt" phím: IME trả <see cref="Keys.ProcessKey"/>; Unikey/EVKey (Telex) khi thấy hai lần D
    /// liên tiếp sẽ xoá chữ "d" (gửi Backspace) rồi gõ "đ" dạng Unicode (<see cref="Keys.Packet"/>), nên lần nhấn D thứ hai bị mất.
    /// Người chơi không dùng Backspace trong game, nên Backspace lúc đang chơi cũng được coi là dấu hiệu.
    /// </summary>
    private bool IsTypingToolKey(Keys key) =>
        key is Keys.ProcessKey or Keys.Packet || (key == Keys.Back && _session.State == GameState.Playing);

    /// <summary>Tạm dừng một lần và hướng dẫn tắt bộ gõ; không tự xử lý thay vì đoán sai phím.</summary>
    private void WarnTypingTool()
    {
        if (_typingToolWarned || _session.State != GameState.Playing)
        {
            return;
        }

        _typingToolWarned = true;
        _session.TogglePause(); // OnStateChanged → ApplyOverlay(Paused), sau đó mới ghi thông báo bên dưới
        _title.Text = "BỘ GÕ ĐANG BẬT";
        _info.Text = "Bộ gõ tiếng Việt (Unikey/EVKey/Telex) đang chặn phím.\nHãy chuyển sang gõ tiếng Anh (Unikey: Ctrl+Shift hoặc Alt+Z) rồi bấm Tiếp tục.";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _session.OnTileHit -= OnTileHit;
            _session.OnEffect -= OnEffect;
            _session.OnStateChanged -= OnStateChanged;
            _session.OnGameEnded -= OnGameEnded;
            _timer.Tick -= OnTick;
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        float frameTime = (float)_clock.Elapsed.TotalSeconds;
        _clock.Restart();
        _loop.Tick(frameTime);
        _view.Invalidate();
    }

    // ---- Observer: phản ứng với sự kiện phát ra từ Core ----

    private void OnTileHit(Tile tile, int points)
    {
        Services.Audio.PlayNote(tile.Note);

        // TilesHit đã tăng trước khi phát sự kiện: ô vừa chạm là nốt thứ TilesHit - 1 của bài. Sang ô nhịp mới thì đổi hợp âm đệm.
        int noteIndex = _session.TilesHit - 1;
        int barId = _harmony.BarIdAt(noteIndex);
        if (barId != _lastBarId)
        {
            _lastBarId = barId;
            Services.Audio.PlayChord(_harmony.ChordAt(noteIndex));
        }
    }

    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Playing)
        {
            Services.Audio.StartMusic();
        }
        else
        {
            Services.Audio.StopMusic();
            _lastBarId = -1; // chơi lại/tiếp tục: nốt chạm kế tiếp phát lại hợp âm của ô nhịp hiện tại
        }

        ApplyOverlay(state);
    }

    private void OnEffect(GameEffect effect)
    {
        switch (effect)
        {
            case GameEffect.SlowStarted:
                Services.Audio.PlaySlow();
                break;
            case GameEffect.ShieldGained:
                Services.Audio.PlayShield();
                break;
            case GameEffect.ShieldUsed:
                Services.Audio.PlayBlocked();
                break;
        }
    }

    private void OnGameEnded(GameEndReason reason)
    {
        if (_session.State == GameState.GameOver)
        {
            Services.Audio.PlayError();
        }
        else if (_session.State == GameState.Win)
        {
            Services.Audio.PlayWin();
        }

        SubmitHighScore();
        ApplyOverlay(_session.State); // cập nhật lại nội dung với điểm cuối cùng
    }

    private void SubmitHighScore()
    {
        if (_session.Score <= 0)
        {
            return;
        }

        var entry = new HighScoreEntry
        {
            Name = Services.Config.PlayerName,
            Score = _session.Score,
            TilesHit = _session.TilesHit,
            AchievedAt = DateTime.Now
        };

        try
        {
            Services.HighScores.Submit(_level.LevelId, entry);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Không thể lưu điểm cao:\n{ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SaveGame()
    {
        try
        {
            Services.Saves.Save(SaveSlot, _session.CreateSnapshot());
            _info.Text = "Đã lưu vào slot 1.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _info.Text = $"Lưu thất bại: {ex.Message}";
        }
    }

    private void ApplyOverlay(GameState state)
    {
        _startButton.Visible = state == GameState.Menu;
        _resumeButton.Visible = state == GameState.Paused;
        _saveButton.Visible = state == GameState.Paused;
        _restartButton.Visible = state != GameState.Menu;
        _menuButton.Visible = state != GameState.Playing;
        _overlay.Visible = state != GameState.Playing;

        switch (state)
        {
            case GameState.Menu:
                _title.Text = "SẴN SÀNG";
                _info.Text = $"{_level.Name}\nNgười chơi: {Services.Config.PlayerName}\nChạm ô sáng đúng thứ tự từ dưới lên.\nPhím: {string.Join(" ", Services.Config.LaneKeys)} hoặc click chuột.\nÔ xanh dương CHẬM · ô xanh lá KHIÊN (đỡ 1 lần chạm sai).";
                break;
            case GameState.Paused:
                _title.Text = "TẠM DỪNG";
                _info.Text = $"Điểm: {_session.Score}   Ô: {_session.TilesHit}";
                break;
            case GameState.Win:
                _title.Text = "HOÀN THÀNH!";
                _info.Text = ResultText();
                break;
            case GameState.GameOver:
                _title.Text = "THUA RỒI";
                _info.Text = ResultText();
                break;
        }
    }

    private string ResultText()
    {
        string reason = _session.EndReason switch
        {
            GameEndReason.Missed => "Bạn đã bỏ lỡ một ô đen.",
            GameEndReason.WrongTap => "Bạn đã chạm nhầm làn.",
            GameEndReason.Completed => "Đã chạm đủ số ô!",
            GameEndReason.TimeUp => "Hết giờ!",
            _ => string.Empty
        };

        return $"Điểm: {_session.Score}   Ô: {_session.TilesHit}\nCombo tốt nhất: {_session.Scoring.BestCombo}\n{reason}";
    }
}

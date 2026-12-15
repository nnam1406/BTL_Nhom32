using PianoTiles.App.Scenes;

namespace PianoTiles.App;

/// <summary>Cửa sổ chính: chứa một "scene" tại một thời điểm và chuyển tiếp phím cho scene hiện tại.</summary>
internal sealed class FrmMain : Form
{
    private readonly SceneManager _scenes;

    public FrmMain(AppServices services)
    {
        Text = "Piano Tiles — MI4090 OOP";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(420, 720);
        BackColor = Theme.Back;
        KeyPreview = true;
        // Tắt IME (bộ gõ tiếng Việt Telex/VNI có sẵn của Windows, IME Trung/Nhật/Hàn) cho cả cửa sổ: khi IME bật, Windows đổi
        // phím chữ thành Keys.ProcessKey nên D/F/J/K không còn nhận ra được (mất phím). Các scene/control con kế thừa giá trị này.
        ImeMode = ImeMode.Disable;
        DoubleBuffered = true;

        _scenes = new SceneManager(this);
        _scenes.Show(new MainMenuScene(services, _scenes));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        _scenes.Current?.HandleKeyDown(e);
        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        _scenes.Current?.HandleKeyUp(e);
        base.OnKeyUp(e);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        _scenes.Current?.ReleaseAllKeys(); // KeyUp sẽ đến cửa sổ khác → xoá trạng thái "đang giữ" để không mất phím
        base.OnDeactivate(e);
    }
}

namespace PianoTiles.App.Scenes;

/// <summary>Quản lý chuyển màn hình: mỗi UC/Level ↔ một Scene (xem docs/GDD.md, bảng ánh xạ).</summary>
internal sealed class SceneManager
{
    private readonly Control _host;

    public SceneManager(Control host)
    {
        _host = host;
    }

    public SceneBase? Current { get; private set; }

    public void Show(SceneBase next)
    {
        SceneBase? previous = Current;
        if (previous != null)
        {
            previous.Deactivate();
            _host.Controls.Remove(previous);
            previous.Dispose();
        }

        Current = next;
        next.Dock = DockStyle.Fill;
        _host.Controls.Add(next);
        next.BringToFront();
        next.Activate(); // luôn là lệnh cuối: Activate có thể gọi Show() lồng nhau
    }
}

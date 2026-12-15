namespace PianoTiles.App.Scenes;

/// <summary>Lớp cơ sở của mọi màn hình (scene). Mỗi scene là một UserControl tự dựng bằng mã.</summary>
internal abstract class SceneBase : UserControl
{
    protected SceneBase(AppServices services, SceneManager scenes)
    {
        Services = services;
        Scenes = scenes;
        BackColor = Theme.Back;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 10f);
        DoubleBuffered = true;
    }

    protected AppServices Services { get; }

    protected SceneManager Scenes { get; }

    /// <summary>Gọi sau khi scene đã được thêm vào cửa sổ.</summary>
    public virtual void Activate()
    {
    }

    /// <summary>Gọi trước khi scene bị gỡ.</summary>
    public virtual void Deactivate()
    {
    }

    public virtual void HandleKeyDown(KeyEventArgs e)
    {
    }

    public virtual void HandleKeyUp(KeyEventArgs e)
    {
    }

    /// <summary>Cửa sổ mất focus: KeyUp của các phím đang giữ sẽ không về nữa.</summary>
    public virtual void ReleaseAllKeys()
    {
    }

    /// <summary>Giữ một control (kích thước tự co giãn) luôn nằm giữa scene.</summary>
    protected void KeepCentered(Control control)
    {
        void Center()
        {
            control.Left = Math.Max(0, (Width - control.Width) / 2);
            control.Top = Math.Max(0, (Height - control.Height) / 2);
        }

        Resize += (_, _) => Center();
        control.SizeChanged += (_, _) => Center();
        Center();
    }
}

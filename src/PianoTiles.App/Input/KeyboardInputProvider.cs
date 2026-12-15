using System.Diagnostics.CodeAnalysis;
using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Patterns;

namespace PianoTiles.App.Input;

/// <summary>
/// Adapter bàn phím/chuột → hàng đợi <see cref="IGameCommand"/>. Phím gán qua config (KeyBinding),
/// không hard-code trong Core. Chống lặp phím (auto-repeat) bằng tập phím đang giữ.
/// </summary>
internal sealed class KeyboardInputProvider : IInputProvider
{
    private readonly Queue<IGameCommand> _queue = new();
    private readonly HashSet<Keys> _held = new();
    private readonly Keys[] _laneKeys;
    private readonly Keys _pauseKey;

    public KeyboardInputProvider(IReadOnlyList<Keys> laneKeys, Keys pauseKey)
    {
        if (laneKeys.Count != 4)
        {
            throw new ArgumentException("Exactly four lane keys are required.", nameof(laneKeys));
        }

        _laneKeys = laneKeys.ToArray();
        _pauseKey = pauseKey;
    }

    public void HandleKeyDown(Keys key)
    {
        if (!_held.Add(key))
        {
            return; // auto-repeat: bỏ qua
        }

        int lane = Array.IndexOf(_laneKeys, key);
        if (lane >= 0)
        {
            _queue.Enqueue(new TapCommand(lane));
        }
        else if (key == _pauseKey)
        {
            _queue.Enqueue(new TogglePauseCommand());
        }
    }

    public void HandleKeyUp(Keys key) => _held.Remove(key);

    /// <summary>
    /// Quên mọi phím đang giữ. Gọi khi cửa sổ mất focus (Alt+Tab, hộp thoại, thông báo Windows...): lúc đó Windows gửi KeyUp
    /// cho cửa sổ khác, nếu không xoá thì phím bị coi là "đang giữ" mãi và lần nhấn kế tiếp bị bỏ qua (mất phím).
    /// </summary>
    public void ReleaseAll() => _held.Clear();

    public void EnqueueTap(int lane) => _queue.Enqueue(new TapCommand(lane));

    public bool TryDequeue([MaybeNullWhen(false)] out IGameCommand command) => _queue.TryDequeue(out command);
}

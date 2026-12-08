using PianoTiles.Core.Rules;

namespace PianoTiles.Core.Interfaces;

/// <summary>Command Pattern: lệnh điều khiển chuẩn hoá, không phụ thuộc thiết bị nhập.</summary>
public interface IGameCommand
{
    void Execute(GameSession session);
}

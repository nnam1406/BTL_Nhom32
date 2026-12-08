using System.Diagnostics.CodeAnalysis;

namespace PianoTiles.Core.Interfaces;

/// <summary>Nguồn nhập (bàn phím, chuột, cảm ứng, mock test). Core chỉ biết interface này (DIP).</summary>
public interface IInputProvider
{
    bool TryDequeue([MaybeNullWhen(false)] out IGameCommand command);
}

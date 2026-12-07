namespace PianoTiles.Core.Exceptions;

/// <summary>Tệp lưu bị hỏng hoặc không khớp với màn chơi hiện tại.</summary>
public sealed class SaveCorruptedException : Exception
{
    public SaveCorruptedException()
    {
    }

    public SaveCorruptedException(string message) : base(message)
    {
    }

    public SaveCorruptedException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

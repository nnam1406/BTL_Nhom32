namespace PianoTiles.Core.Exceptions;

/// <summary>Tệp/cấu hình màn chơi không hợp lệ.</summary>
public sealed class InvalidLevelDataException : Exception
{
    public InvalidLevelDataException()
    {
    }

    public InvalidLevelDataException(string message) : base(message)
    {
    }

    public InvalidLevelDataException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

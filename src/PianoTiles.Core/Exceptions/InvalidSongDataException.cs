namespace PianoTiles.Core.Exceptions;

/// <summary>Tệp/dữ liệu bài nhạc (beatmap) không hợp lệ hoặc không tìm thấy.</summary>
public sealed class InvalidSongDataException : Exception
{
    public InvalidSongDataException()
    {
    }

    public InvalidSongDataException(string message) : base(message)
    {
    }

    public InvalidSongDataException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

namespace SatisfactoryLedger.World.SaveFile;

public sealed class SaveFileException : Exception
{
    public SaveFileException(string message) : base(message)
    {
    }

    public SaveFileException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

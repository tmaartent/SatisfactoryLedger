namespace SatisfactoryLedger.Catalog.Imports.Exceptions;

internal sealed class InvalidMapArtException(string message, Exception innerException) : Exception(message, innerException);

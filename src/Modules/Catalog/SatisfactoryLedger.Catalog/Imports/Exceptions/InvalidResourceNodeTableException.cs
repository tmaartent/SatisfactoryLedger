namespace SatisfactoryLedger.Catalog.Imports.Exceptions;

internal sealed class InvalidResourceNodeTableException(string message, Exception innerException) : Exception(message, innerException);
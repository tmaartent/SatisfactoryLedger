namespace SatisfactoryLedger.Catalog.Imports.Exceptions;

internal sealed class InvalidDocsFileException(string message, Exception innerException) : Exception(message, innerException);
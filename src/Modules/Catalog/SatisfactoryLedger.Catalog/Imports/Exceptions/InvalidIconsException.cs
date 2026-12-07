namespace SatisfactoryLedger.Catalog.Imports.Exceptions;

internal sealed class InvalidIconsException(string message, Exception innerException) : Exception(message, innerException);

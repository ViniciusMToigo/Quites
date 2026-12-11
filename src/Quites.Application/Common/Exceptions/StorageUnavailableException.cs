namespace Quites.Application.Common.Exceptions;

/// <summary>File storage is not configured or did not answer. Trying again later may work.</summary>
public sealed class StorageUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

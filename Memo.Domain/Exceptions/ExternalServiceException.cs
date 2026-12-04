namespace Memo.Domain.Exceptions;

/// <summary>Falha ao consultar um serviço de terceiros.</summary>
public sealed class ExternalServiceException(string message, Exception? innerException = null)
    : Exception(message, innerException);

namespace OrderManagement.Application.Abstractions;

public sealed class ConcurrencyConflictException(Exception? innerException = null)
    : Exception("Os dados foram alterados por outra operação ao mesmo tempo.", innerException);

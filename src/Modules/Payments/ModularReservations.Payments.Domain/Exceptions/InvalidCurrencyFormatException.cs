using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class InvalidCurrencyFormatException(string currency)
    : DomainException($"Currency '{currency}' must contain at least three uppercase letters.")
{
    public string Currency { get; } = currency;
}

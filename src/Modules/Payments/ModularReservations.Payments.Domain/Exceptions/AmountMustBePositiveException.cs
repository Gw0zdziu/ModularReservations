using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class AmountMustBePositiveException(decimal amount) : DomainException($"Amount must be positive. Current value: {amount}")
{
}

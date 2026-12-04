using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class PaymentDateNotUtcException(DateTimeKind kind) : DomainException($"Payment date must be in UTC, but was in {kind}.")
{

}

using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class CreatedDateNotUtcException(DateTimeKind kind) : DomainException($"Created date must be in UTC, but was in {kind}.")
{

}

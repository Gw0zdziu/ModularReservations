using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class EmptyUserIdException() : DomainException("User id cannot be empty.")
{
}

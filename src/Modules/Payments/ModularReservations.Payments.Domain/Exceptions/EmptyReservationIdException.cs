using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class EmptyReservationIdException() : DomainException("Reservation id cannot be empty.")
{
}

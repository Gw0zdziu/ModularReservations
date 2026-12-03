using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Payments.Domain.Events.Payments;

public record PaymentInitiatedEvent(
    Guid PaymentId,
    string PaymentMethod,
    decimal Amount,
    DateTime CreatedDate,
    Guid ReservationId,
    string Currency,
    Guid UserId) : IEvent;

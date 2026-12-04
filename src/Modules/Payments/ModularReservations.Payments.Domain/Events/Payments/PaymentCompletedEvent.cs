using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Payments.Domain.Events.Payments;

public record PaymentCompletedEvent(Guid ReservationId) : IEvent;

using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Reservations.Application.IntegrationEvents.PaymentCompleted;

public record PaymentCompletedEvent(Guid ReservationId) : IEvent;

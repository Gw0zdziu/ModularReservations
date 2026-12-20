using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Reservations.Application.IntegrationEvents.ReservationCancelled;

public record ReservationCancelledEvent(Guid ReservationId): IEvent;

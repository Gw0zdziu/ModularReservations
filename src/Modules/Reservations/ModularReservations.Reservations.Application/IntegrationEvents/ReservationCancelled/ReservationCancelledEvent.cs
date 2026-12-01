using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Reservations.Application.IntegrationEvents;

public record ReservationCancelledEvent(Guid ReservationId): IEvent;

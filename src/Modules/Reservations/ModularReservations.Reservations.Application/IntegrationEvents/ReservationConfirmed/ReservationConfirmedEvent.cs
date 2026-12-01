using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Reservations.Application.IntegrationEvents;

public record ReservationConfirmedIntegrationEvent(Guid ReservationId, Guid ScreeningId, Guid SeatId, Guid UserId) : IEvent;

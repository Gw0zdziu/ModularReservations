using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Reservations.Application.IntegrationEvents.ReservationConfirmed;

public record ReservationConfirmedIntegrationEvent(Guid ReservationId, Guid ScreeningId, Guid SeatId, Guid UserId) : IEvent;

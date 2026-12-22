using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Statuses;

namespace ModularReservations.Reservations.Application.Tests.Helpers;

internal static class ReservationTestExtensions
{
    // Moves a Pending reservation to the status only through domain methods, as production code would.
    public static Reservation WithStatus(this Reservation reservation, ReservationStatus status)
    {
        switch (status)
        {
            case ReservationStatus.Confirmed:
                reservation.ConfirmReservation();
                break;
            case ReservationStatus.Expired:
                reservation.ExpireReservation(reservation.ExpirationDate);
                break;
            case ReservationStatus.Cancelled:
                reservation.ConfirmReservation();
                reservation.CancelReservation(reservation.UserId, reservation.ReservationDate.AddHours(6), reservation.ReservationDate);
                break;
        }
        return reservation;
    }
}

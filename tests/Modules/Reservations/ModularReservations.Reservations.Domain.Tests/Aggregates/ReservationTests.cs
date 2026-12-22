using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Exceptions;
using ModularReservations.Reservations.Domain.Exceptions.Reservations;
using ModularReservations.Reservations.Domain.Statuses;


namespace ModularReservations.Reservations.Domain.Tests.Aggregates;

public class ReservationTests
{
    private static readonly Guid ReservationId = Guid.NewGuid();
    private static readonly Guid ScreeningId = Guid.NewGuid();
    private static readonly Guid SeatId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime ScreeningDate = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ReservationDate = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new DateTime(2026, 1, 10, 12, 10, 0, DateTimeKind.Utc);




    private static Reservation NewReservation(
        Guid? reservationId = null,
        Guid? screeningId = null,
        Guid? seatId = null,
        Guid? userId = null,
        DateTime? reservationDate = null,
        DateTime? now = null) => Reservation.Create(reservationId ?? ReservationId, now ?? Now, screeningId ?? ScreeningId, reservationDate ?? ReservationDate, seatId ?? SeatId, userId ?? UserId);


    public class Create
    {
        [Fact]
    public void Create_DefaultReservationDate_ThrowsReservationDateRequiredException()
    {
        var result = () => NewReservation(reservationDate: default(DateTime));
        Assert.Throws<ReservationDateRequiredException>(result);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_OtherKindReservationDate_ThrowsReservationDateNotUtcException(DateTimeKind dateTimeKind)
    {
        var result = () => NewReservation(reservationDate: new DateTime(2026, 1, 10, 12, 0, 0, dateTimeKind));
        Assert.Throws<ReservationDateNotUtcException>(result);
    }

    [Fact]
    public void Create_ReservationDateGreaterThanNow_ThrowsReservationDateInFutureException()
    {

        var result = () =>
            NewReservation(reservationDate: new DateTime(2026, 1, 11, 12, 0, 0, DateTimeKind.Utc),
                now: new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc));
        Assert.Throws<ReservationDateInFutureException>(result);
    }

    [Fact]
    public void Create_ReservationDateWith15MinutesLessThanNow_ThrowsReservationAlreadyExpiredException()
    {
        var result = () =>
            NewReservation(reservationDate: new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc),
                now: new DateTime(2026, 1, 10, 12, 20, 0, DateTimeKind.Utc));
        Assert.Throws<ReservationAlreadyExpiredException>(result);
    }

    [Fact]
    public void Create_ScreeningIdIsEmpty_ThrowsEmptyScreeningIdException()
    {
        var result = () => NewReservation(screeningId: Guid.Empty);
        Assert.Throws<EmptyScreeningIdException>(result);
    }

    [Fact]
    public void Create_SeatIdIsEmpty_ThrowsEmptySeatIdException()
    {
        var result = () => NewReservation(seatId: Guid.Empty);
        Assert.Throws<EmptySeatIdException>(result);
    }

    [Fact]
    public void Create_UserIdIsEmpty_ThrowsEmptyUserIdException()
    {
        var result = () => NewReservation(userId: Guid.Empty);
        Assert.Throws<EmptyUserIdException>(result);
    }

    [Fact]
    public void Create_ReservationIdIsEmpty_ThrowsEmptyReservationIdException()
    {
        var result = () => NewReservation(reservationId: Guid.Empty);
        Assert.Throws<EmptyReservationIdException>(result);
    }

    [Fact]
    public void Create_ValidParameters_CreatesReservation()
    {
        var result = NewReservation();
        Assert.Equal(ReservationId, result.Id);
        Assert.Equal(result.ScreeningId, ScreeningId);
        Assert.Equal(ReservationStatus.Pending, result.Status);
        Assert.Equal(ReservationDate.AddMinutes(15), result.ExpirationDate);
    }
    }


    public class ExpireReservation
    {
        [Fact]
        public void ExpireReservation_ReservationStatusIsExpired_ThrowsInvalidReservationStatusException()
        {
            var result = NewReservation();
            result.ExpireReservation(Now.AddHours(1));
            var exception = () => result.ExpireReservation(Now.AddMinutes(1));
            Assert.Throws<InvalidReservationStatusException>(exception);
        }

        [Fact]
        public void ExpireReservation_ReservationStatusIsConfirmed_ThrowsInvalidReservationStatusException()
        {
            var result = NewReservation();
            result.ConfirmReservation();
            var exception = () => result.ExpireReservation(Now.AddMinutes(1));
            Assert.Throws<InvalidReservationStatusException>(exception);
        }



        [Fact]
        public void ExpireReservation_SuccessfullyExpireReservation_ChangeReservationStatusOnExpired()
        {
            var result = NewReservation();
            result.ExpireReservation(Now.AddHours(1));
            Assert.Equal(ReservationStatus.Expired, result.Status);
        }
    }


    public class ConfirmReservation
    {

        [Fact]
        public void ConfirmReservation_ReservationStatusOtherThanPending_ThrowsInvalidReservationStatusException()
        {
            var result = NewReservation();
            result.ExpireReservation(Now.AddHours(1));
            var exception = result.ConfirmReservation;
            Assert.Throws<InvalidReservationStatusException>(exception);
        }

        [Fact]
        public void ConfirmReservation_SuccessfullyConfirmReservation_ChangeReservationStatusOnConfirmed()
        {
            var result = NewReservation();
            result.ConfirmReservation();
            Assert.Equal(ReservationStatus.Confirmed, result.Status);
        }

    }

    public class CancelReservation
    {
        [Fact]
        public void CancelReservation_ReservationStatusIsExpired_ThrowsInvalidReservationStatusException()
        {
            var result = NewReservation();
            result.ExpireReservation(Now.AddHours(1));
            var exception = () => result.CancelReservation(UserId,ScreeningDate, Now);
            Assert.Throws<InvalidReservationStatusException>(exception);
        }

        [Fact]
        public void CancelReservation_NowDateGreaterThanScreeningDate_ThrowsScreeningAlreadyStartedException()
        {
            var result = NewReservation();
            result.ConfirmReservation();
            var exception = () => result.CancelReservation(UserId,ScreeningDate, ScreeningDate.AddHours(1));
            Assert.Throws<ScreeningAlreadyStartedException>(exception);
        }

        [Fact]
        public void CancelReservation_NowAfterCancellationDeadline_ThrowsCancellationDeadlinePassedException()
        {
            var result = NewReservation();
            result.ConfirmReservation();
            var exception = () => result.CancelReservation(UserId, ScreeningDate, ScreeningDate.AddMinutes(-10));
            Assert.Throws<CancellationDeadlinePassedException>(exception);
        }

        [Fact]
        public void CancelReservation_NowEqualsCancellationDeadline_ThrowsCancellationDeadlinePassedException()
        {
            var result = NewReservation();
            result.ConfirmReservation();
            var exception = () => result.CancelReservation(UserId, ScreeningDate, ScreeningDate.AddMinutes(-30));
            Assert.Throws<CancellationDeadlinePassedException>(exception);
        }

        [Fact]
        public void CancelReservation_ReservationNotOwnedByUserId_ThrowsReservationNotOwnedByUserException()
        {
            var result = NewReservation();
            result.ConfirmReservation();
            var exception = () => result.CancelReservation(Guid.NewGuid(), ScreeningDate, ScreeningDate.AddHours(-1));
            Assert.Throws<ReservationNotOwnedByUserException>(exception);
        }

        [Fact]
        public void CancelReservation_SuccessfullyConfirmReservation_ChangeReservationStatusOnCancelled()
        {
            var result = NewReservation();
            result.ConfirmReservation();
            result.CancelReservation(UserId, ScreeningDate, ScreeningDate.AddHours(-1));
            Assert.Equal(ReservationStatus.Cancelled, result.Status);
        }
    }
}

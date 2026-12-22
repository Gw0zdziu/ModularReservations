using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Events.Screenings;
using ModularReservations.Reservations.Domain.Exceptions;
using ModularReservations.Reservations.Domain.Exceptions.Reservations;
using ModularReservations.Reservations.Domain.Exceptions.Screenings;
using ModularReservations.Reservations.Domain.ValueObjects;

namespace ModularReservations.Reservations.Domain.Tests.Aggregates;

public class ScreeningTests
{
    private static readonly Guid MovieId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid ReservationId = Guid.NewGuid();
    private static readonly DateTime Now = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ScreeningDate = new DateTime(2026, 1, 10, 18, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ReservationDate = new DateTime(2026, 1, 10, 17, 0, 0, DateTimeKind.Utc);

    private static IReadOnlyCollection<SeatPosition> NewSeatPositions() =>
        new List<SeatPosition> { new(1, 1), new(1, 2), new(1, 3), new(1, 4) };

    private static Screening NewScreening(
        DateTime? screeningDate = null,
        DateTime? now = null,
        Guid? movieId = null,
        IReadOnlyCollection<SeatPosition>? seatPositions = null) =>
        Screening.Create(screeningDate ?? ScreeningDate, now ?? Now, movieId ?? MovieId, seatPositions ?? NewSeatPositions());

    public class Create
    {
        [Fact]
        public void Create_DefaultScreeningDate_ThrowsScreeningDateRequiredException()
        {
            var result = () => NewScreening(screeningDate: default(DateTime));
            Assert.Throws<ScreeningDateRequiredException>(result);
        }

        [Theory]
        [InlineData(DateTimeKind.Local)]
        [InlineData(DateTimeKind.Unspecified)]
        public void Create_OtherKindScreeningDate_ThrowsScreeningDateNotUtcException(DateTimeKind dateTimeKind)
        {
            var result = () => NewScreening(screeningDate: new DateTime(2026, 1, 10, 18, 0, 0, dateTimeKind));
            Assert.Throws<ScreeningDateNotUtcException>(result);
        }

        [Fact]
        public void Create_ScreeningDateLessThanNow_ThrowsScreeningDateNotInFutureException()
        {
            var result = () => NewScreening(screeningDate: Now.AddHours(-1));
            Assert.Throws<ScreeningDateNotInFutureException>(result);
        }

        [Fact]
        public void Create_ScreeningDateEqualsNow_ThrowsScreeningDateNotInFutureException()
        {
            var result = () => NewScreening(screeningDate: Now);
            Assert.Throws<ScreeningDateNotInFutureException>(result);
        }

        [Fact]
        public void Create_MovieIdIsEmpty_ThrowsEmptyMovieIdException()
        {
            var result = () => NewScreening(movieId: Guid.Empty);
            Assert.Throws<EmptyMovieIdException>(result);
        }

        [Fact]
        public void Create_SeatPositionsIsNull_ThrowsScreeningSeatsRequiredException()
        {
            var result = () => Screening.Create(ScreeningDate, Now, MovieId, null);
            Assert.Throws<ScreeningSeatsRequiredException>(result);
        }

        [Fact]
        public void Create_SeatPositionsIsEmpty_ThrowsScreeningSeatsRequiredException()
        {
            var result = () => NewScreening(seatPositions: new List<SeatPosition>());
            Assert.Throws<ScreeningSeatsRequiredException>(result);
        }

        [Fact]
        public void Create_AtLeastOneSeatPositionIsNull_ThrowsScreeningSeatsRequiredException()
        {
            var seatPositions = new List<SeatPosition?> { new(1, 1), new(1, 2), null, new(1, 3) };
            var result = () => NewScreening(seatPositions: seatPositions!);
            Assert.Throws<ScreeningSeatsRequiredException>(result);
        }

        [Fact]
        public void Create_DuplicateSeatPosition_ThrowsDuplicateSeatPositionException()
        {
            var seatPositions = new List<SeatPosition> { new(1, 1), new(1, 2), new(1, 3), new(1, 2) };
            var result = () => NewScreening(seatPositions: seatPositions);
            Assert.Throws<DuplicateSeatPositionException>(result);
        }

        [Fact]
        public void Create_ValidParameters_CreatesScreening()
        {
            var result = NewScreening();
            Assert.Equal(MovieId, result.MovieId);
            Assert.Equal(ScreeningDate, result.ScreeningDate);
            Assert.Equal(4, result.Seats.Count);
            Assert.All(result.Seats, seat => Assert.False(seat.IsReserved));
        }
    }

    public class ReserveSeat
    {
        [Fact]
        public void ReserveSeat_DefaultReservationDate_ThrowsReservationDateRequiredException()
        {
            var screening = NewScreening();
            var result = () => screening.ReserveSeat(screening.Seats.First().Id, UserId, default(DateTime), ReservationId);
            Assert.Throws<ReservationDateRequiredException>(result);
        }

        [Theory]
        [InlineData(DateTimeKind.Local)]
        [InlineData(DateTimeKind.Unspecified)]
        public void ReserveSeat_OtherKindReservationDate_ThrowsReservationDateNotUtcException(DateTimeKind dateTimeKind)
        {
            var screening = NewScreening();
            var result = () => screening.ReserveSeat(screening.Seats.First().Id, UserId, new DateTime(2026, 1, 10, 17, 0, 0, dateTimeKind), ReservationId);
            Assert.Throws<ReservationDateNotUtcException>(result);
        }

        [Fact]
        public void ReserveSeat_ReservationDateGreaterThanScreeningDate_ThrowsScreeningAlreadyStartedException()
        {
            var screening = NewScreening();
            var result = () => screening.ReserveSeat(screening.Seats.First().Id, UserId, ScreeningDate.AddMinutes(30), ReservationId);
            Assert.Throws<ScreeningAlreadyStartedException>(result);
        }

        [Fact]
        public void ReserveSeat_UserIdIsEmpty_ThrowsEmptyUserIdException()
        {
            var screening = NewScreening();
            var result = () => screening.ReserveSeat(screening.Seats.First().Id, Guid.Empty, ReservationDate, ReservationId);
            Assert.Throws<EmptyUserIdException>(result);
        }

        [Fact]
        public void ReserveSeat_ReservationIdIsEmpty_ThrowsEmptyReservationIdException()
        {
            var screening = NewScreening();
            var seat = screening.Seats.First();
            var result = () => screening.ReserveSeat(seat.Id, UserId, ReservationDate, Guid.Empty);
            Assert.Throws<EmptyReservationIdException>(result);
            Assert.False(seat.IsReserved);
            Assert.Empty(screening.Events);
        }

        [Fact]
        public void ReserveSeat_SeatNotFound_ThrowsSeatNotFoundException()
        {
            var screening = NewScreening();
            var result = () => screening.ReserveSeat(Guid.NewGuid(), UserId, ReservationDate, ReservationId);
            Assert.Throws<SeatNotFoundException>(result);
        }

        [Fact]
        public void ReserveSeat_SeatAlreadyReserved_ThrowsSeatAlreadyReservedException()
        {
            var screening = NewScreening();
            var seatId = screening.Seats.First().Id;
            screening.ReserveSeat(seatId, UserId, ReservationDate, ReservationId);
            var result = () => screening.ReserveSeat(seatId, Guid.NewGuid(), ReservationDate, Guid.NewGuid());
            Assert.Throws<SeatAlreadyReservedException>(result);
        }

        [Fact]
        public void ReserveSeat_ValidParameters_ReservesSeat()
        {
            var screening = NewScreening();
            var seat = screening.Seats.First();
            screening.ReserveSeat(seat.Id, UserId, ReservationDate, ReservationId);
            Assert.True(seat.IsReserved);
        }

        [Fact]
        public void ReserveSeat_ValidParameters_AddsSeatReservedEvent()
        {
            var screening = NewScreening();
            var seatId = screening.Seats.First().Id;
            screening.ReserveSeat(seatId, UserId, ReservationDate, ReservationId);
            var @event = Assert.IsType<SeatReservedEvent>(Assert.Single(screening.Events));
            Assert.Equal(screening.Id, @event.ScreeningId);
            Assert.Equal(seatId, @event.SeatId);
            Assert.Equal(UserId, @event.UserId);
            Assert.Equal(ReservationDate, @event.ReservationDate);
            Assert.Equal(ReservationId, @event.ReservationId);
        }
    }

    public class ReleaseSeat
    {
        [Fact]
        public void ReleaseSeat_SeatNotFound_ThrowsSeatNotFoundException()
        {
            var screening = NewScreening();
            var result = () => screening.ReleaseSeat(Guid.NewGuid());
            Assert.Throws<SeatNotFoundException>(result);
        }

        [Fact]
        public void ReleaseSeat_SeatNotReserved_ThrowsSeatNotReservedException()
        {
            var screening = NewScreening();
            var seatId = screening.Seats.First().Id;
            var result = () => screening.ReleaseSeat(seatId);
            Assert.Throws<SeatNotReservedException>(result);
        }

        [Fact]
        public void ReleaseSeat_ReservedSeat_ReleasesSeat()
        {
            var screening = NewScreening();
            var seat = screening.Seats.First();
            screening.ReserveSeat(seat.Id, UserId, ReservationDate, ReservationId);
            screening.ReleaseSeat(seat.Id);
            Assert.False(seat.IsReserved);
        }

        [Fact]
        public void ReleaseSeat_ReservedSeat_AddsSeatReleasedEvent()
        {
            var screening = NewScreening();
            var seatId = screening.Seats.First().Id;
            screening.ReserveSeat(seatId, UserId, ReservationDate, ReservationId);
            screening.ReleaseSeat(seatId);
            var @event = Assert.IsType<SeatReleasedEvent>(screening.Events.Last());
            Assert.Equal(screening.Id, @event.ScreeningId);
            Assert.Equal(seatId, @event.SeatId);
        }
    }
}

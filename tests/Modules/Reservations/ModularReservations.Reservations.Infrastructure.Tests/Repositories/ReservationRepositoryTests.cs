using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Statuses;
using ModularReservations.Reservations.Infrastructure.DbContextReservations;
using ModularReservations.Reservations.Infrastructure.Repositories;

namespace ModularReservations.Reservations.Infrastructure.Tests.Repositories;

public class ReservationRepositoryTests
{
    private readonly DbContextOptions<ReservationsDbContext> _dbContextOptions;

    public ReservationRepositoryTests()
    {
        _dbContextOptions = new DbContextOptionsBuilder<ReservationsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
    }

    #region GetByIdAsync

    [Fact]
    public async Task GetByIdAsync_ValidReservationId_ReturnReservation()
    {
        await using var context = new ReservationsDbContext(_dbContextOptions);
        var reservationId = Guid.NewGuid();
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow;
        var now = DateTime.UtcNow;
        var newReservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        context.Reservations.Add(newReservation);
        await context.SaveChangesAsync();

        var reservationRepository = new ReservationRepository(context);
        var result = await reservationRepository.GetByIdAsync(reservationId);
        Assert.Equal(screeningId, result!.ScreeningId);
    }

    [Fact]
    public async Task GetByIdAsync_InvalidReservationId_ReturnNull()
    {
        await using var context = new ReservationsDbContext(_dbContextOptions);
        var reservationId = Guid.NewGuid();
        var fakeReservationId = Guid.NewGuid();
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow;
        var now = DateTime.UtcNow;
        var newReservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        context.Reservations.Add(newReservation);
        context.SaveChanges();

        var reservationRepository = new ReservationRepository(context);
        var result = await reservationRepository.GetByIdAsync(fakeReservationId);
        Assert.Null(result);
    }

    #endregion

    #region Update

    [Fact]
    public async Task Update_ValidReservationId_ReturnReservation()
    {
        await using var context = new ReservationsDbContext(_dbContextOptions);
        var reservationId = Guid.NewGuid();
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow;
        var now = DateTime.UtcNow;
        var newReservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        context.Reservations.Add(newReservation);
        await context.SaveChangesAsync();
        newReservation.ConfirmReservation();
        var reservationRepository = new ReservationRepository(context);
        reservationRepository.Update(newReservation);
        var updatedReservation = context.Reservations.First(x => x.Id == reservationId);
        Assert.Equal(ReservationStatus.Confirmed, updatedReservation.Status);
    }

    #endregion

    #region AddAsync

    [Fact]
    public async Task AddAsync_ValidReservationId_ReturnReservation()
    {
        await using var context = new ReservationsDbContext(_dbContextOptions);
        var reservationId = Guid.NewGuid();
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow;
        var now = DateTime.UtcNow;
        var newReservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        var reservationRepository = new ReservationRepository(context);
        await reservationRepository.AddAsync(newReservation);
        await context.SaveChangesAsync();
        var updatedReservation = context.Reservations.First(x => x.Id == reservationId);
        Assert.Equal(ReservationStatus.Pending, updatedReservation.Status);
        Assert.Equal(screeningId, updatedReservation.ScreeningId);
    }

    #endregion

    #region GetExpiredPendingAsync

    [Fact]
    public async Task GetExpiredPendingAsync_ExpirationDateEarlierThanNow_ReturnReservations()
    {
        await using var context = new ReservationsDbContext(_dbContextOptions);
        var reservationId = Guid.NewGuid();
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow;
        var now = DateTime.UtcNow;
        var newReservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        context.Reservations.Add(newReservation);
        await context.SaveChangesAsync();
        var reservationRepository = new ReservationRepository(context);
        var fakeNow = DateTime.UtcNow.AddMinutes(30);
        var result = await reservationRepository.GetExpiredPendingAsync(fakeNow);
        Assert.Single(result);
    }

    [Fact]
    public async Task GetExpiredPendingAsync_ExpirationTimeExpired_ReturnEmptyList()
    {
        await using var context = new ReservationsDbContext(_dbContextOptions);
        var reservationId = Guid.NewGuid();
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow;
        var now = DateTime.UtcNow;
        var newReservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        context.Reservations.Add(newReservation);
        await context.SaveChangesAsync();
        var reservationRepository = new ReservationRepository(context);
        var fakeNow = DateTime.UtcNow.AddMinutes(-2);
        var result = await reservationRepository.GetExpiredPendingAsync(fakeNow);
        Assert.Empty(result);
    }

    #endregion
}

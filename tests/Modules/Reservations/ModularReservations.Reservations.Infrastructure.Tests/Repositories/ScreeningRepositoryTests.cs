using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Entities;
using ModularReservations.Reservations.Domain.ValueObjects;
using ModularReservations.Reservations.Infrastructure.DbContextReservations;
using ModularReservations.Reservations.Infrastructure.Repositories;

namespace ModularReservations.Reservations.Infrastructure.Tests.Repositories;

public class ScreeningRepositoryTests
{
     private readonly DbContextOptions<ReservationsDbContext> _dbContextOptions;

     public ScreeningRepositoryTests()
     {
          _dbContextOptions = new DbContextOptionsBuilder<ReservationsDbContext>()
               .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
               .Options;
     }

     #region GetByIdAsync

     [Fact]
     public async Task GetByIdAsync_ValidScreeningId_ReturnsScreening()
     {
          await using var context = new ReservationsDbContext(_dbContextOptions);
          var movieId = Guid.NewGuid();
          var screeningDate = DateTime.UtcNow.AddDays(1);
          var now = DateTime.UtcNow;
          var seatPositions = new List<SeatPosition>()
          {
               new(1, 1),
               new(1,2),
               new(2,1),
               new(2,2)
          };
          var newScreening = Screening.Create(screeningDate, now, movieId, seatPositions);
          await context.AddAsync(newScreening);
          await context.SaveChangesAsync();
          var screeningRepository = new ScreeningRepository(context);
          var result = await screeningRepository.GetByIdAsync(newScreening.Id);
          Assert.Equal(movieId, result!.MovieId);
     }

     [Fact]
     public async Task GetByIdAsync_InvalidScreeningId_ReturnsNull()
     {
          await using var context = new ReservationsDbContext(_dbContextOptions);
          var invalidScreeningId = Guid.NewGuid();
          var movieId = Guid.NewGuid();
          var screeningDate = DateTime.UtcNow.AddDays(1);
          var now = DateTime.UtcNow;
          var seatPositions = new List<SeatPosition>()
          {
               new(1, 1),
               new(1,2),
               new(2,1),
               new(2,2)
          };
          var newScreening = Screening.Create(screeningDate, now, movieId, seatPositions);
          await context.AddAsync(newScreening);
          await context.SaveChangesAsync();
          var screeningRepository = new ScreeningRepository(context);
          var result = await screeningRepository.GetByIdAsync(invalidScreeningId);
          Assert.Null(result);
     }

     #endregion

     #region Update

     [Fact]
     public async Task Update_ValidData_SuccessfullyUpdateScreening()
     {
          await using var context = new ReservationsDbContext(_dbContextOptions);
          var movieId = Guid.NewGuid();
          var screeningDate = DateTime.UtcNow.AddDays(1);
          var now = DateTime.UtcNow;
          var userId = Guid.NewGuid();
          var reservationId = Guid.NewGuid();
          var seatPositions = new List<SeatPosition>()
          {
               new(1, 1),
               new(1,2),
               new(2,1),
               new(2,2)
          };
          var newScreening = Screening.Create(screeningDate, now, movieId, seatPositions);
          var seatToReserving = newScreening.Seats.First(x => x.Position == new SeatPosition(1, 1));
          await context.AddAsync(newScreening);
          await context.SaveChangesAsync();
          newScreening.ReserveSeat(seatToReserving.Id, userId, screeningDate.AddDays(-1), reservationId);
          var screeningRepository = new ScreeningRepository(context);
          screeningRepository.Update(newScreening);
          var reservedSeatCount = context.Screenings.First(x => x.Id == newScreening.Id).Seats.First(x => x.Position == new SeatPosition(1, 1));
          Assert.True(reservedSeatCount.IsReserved);
     }

     #endregion

     #region AddAsync

     [Fact]
     public async Task AddAsync_CorrectData_SuccessfullyAddScreening()
     {
          await using var context = new ReservationsDbContext(_dbContextOptions);
          var movieId = Guid.NewGuid();
          var screeningDate = DateTime.UtcNow.AddDays(1);
          var now = DateTime.UtcNow;
          var seatPositions = new List<SeatPosition>()
          {
               new(1, 1),
               new(1,2),
               new(2,1),
               new(2,2)
          };
          var newScreening = Screening.Create(screeningDate, now, movieId, seatPositions);
          var screeningRepository = new ScreeningRepository(context);
          await screeningRepository.AddAsync(newScreening);
          await context.SaveChangesAsync();
          var addedScreening = context.Screenings.First(x => x.Id == newScreening.Id);
          Assert.Equal(addedScreening.Id, newScreening.Id);
     }

     #endregion
}


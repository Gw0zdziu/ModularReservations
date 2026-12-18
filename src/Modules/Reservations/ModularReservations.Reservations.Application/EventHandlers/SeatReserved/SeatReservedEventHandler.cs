using Microsoft.Extensions.Logging;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Events.Screenings;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Shared.Events;
using ModularReservations.Shared.Exceptions;
using ModularReservations.Shared.Interfaces.Event;
using ModularReservations.Shared.UnitOfWorks;

namespace ModularReservations.Reservations.Application.EventHandlers.SeatReserved;

public sealed class SeatReservedEventHandler : IEventHandler<SeatReservedEvent>
{
    private readonly IReservationRepository _reservationRepository;
    private readonly IScreeningRepository _screeningRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SeatReservedEventHandler> _logger;
    private readonly TimeProvider _timeProvider;


    public SeatReservedEventHandler(IReservationRepository reservationRepository, TimeProvider timeProvider, IUnitOfWork unitOfWork, IScreeningRepository screeningRepository, ILogger<SeatReservedEventHandler> logger)
    {
        _reservationRepository = reservationRepository;
        _timeProvider = timeProvider;
        _unitOfWork = unitOfWork;
        _screeningRepository = screeningRepository;
        _logger = logger;
    }

    public async Task HandleAsync(SeatReservedEvent @event, Guid messageId, CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        Reservation reservation;
        try
        {
            reservation  = Reservation.Create(@event.ReservationId, now, @event.ScreeningId, @event.ReservationDate, @event.SeatId, @event.UserId);
        }
        catch (DomainException exception)
        {
           var screening = await _screeningRepository.GetByIdAsync(@event.ScreeningId, cancellationToken);
           if (screening is null)
           {
               _logger.LogError(exception,
                   "Reservation {ReservationId} could not be created for user {UserId} and screening {ScreeningId} was not found. Seat {SeatId} was not released",
                   @event.ReservationId, @event.UserId, @event.ScreeningId, @event.SeatId);
               await _unitOfWork.CommitAsync(cancellationToken);
               return;
           }
           screening.ReleaseSeat(@event.SeatId);
           await _unitOfWork.CommitAsync(cancellationToken);
           _logger.LogWarning(exception,
               "Reservation {ReservationId} could not be created for user {UserId}. Seat {SeatId} in screening {ScreeningId} was released",
               @event.ReservationId, @event.UserId, @event.SeatId, @event.ScreeningId);
           return;
        }
        await _reservationRepository.AddAsync(reservation, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
    }


}

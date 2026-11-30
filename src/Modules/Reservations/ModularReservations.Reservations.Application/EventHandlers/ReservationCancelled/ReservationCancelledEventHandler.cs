using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Application.Interfaces;
using ModularReservations.Reservations.Domain.Events.Reservations;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Reservations.Application.EventHandlers.ReservationCancelled;

public sealed class ReservationCancelledEventHandler : IEventHandler<ReservationCancelledEvent>
{
    private readonly IScreeningRepository _screeningRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReservationCancelledEventHandler(IScreeningRepository screeningRepository, IUnitOfWork unitOfWork)
    {
        _screeningRepository = screeningRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task HandleAsync(ReservationCancelledEvent @event, Guid messageId, CancellationToken cancellationToken = default)
    {
        var screening = await _screeningRepository.GetByIdAsync(@event.ScreeningId, cancellationToken);
        if (screening is null)
        {
            throw new ScreeningNotFoundException(@event.ScreeningId);
        }
        screening.ReleaseSeat(@event.SeatId);
        _screeningRepository.Update(screening);
        await _unitOfWork.CommitAsync(cancellationToken);
    }
}

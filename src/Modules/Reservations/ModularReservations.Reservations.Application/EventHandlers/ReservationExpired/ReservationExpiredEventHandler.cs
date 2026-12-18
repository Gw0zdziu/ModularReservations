using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Events.Reservations;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Shared.Events;
using ModularReservations.Shared.Interfaces.Event;
using ModularReservations.Shared.UnitOfWorks;

namespace ModularReservations.Reservations.Application.EventHandlers.ReservationExpired;

public sealed class ReservationExpiredEventHandler : IEventHandler<ReservationExpiredEvent>
{
    private readonly IScreeningRepository _screeningRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReservationExpiredEventHandler(IScreeningRepository screeningRepository, IUnitOfWork unitOfWork)
    {
        _screeningRepository = screeningRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task HandleAsync(ReservationExpiredEvent @event, Guid messageId, CancellationToken cancellationToken = default)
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

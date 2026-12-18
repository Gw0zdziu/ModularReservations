using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Shared.Events;
using ModularReservations.Shared.Interfaces.Event;
using ModularReservations.Shared.UnitOfWorks;

namespace ModularReservations.Reservations.Application.IntegrationEvents.PaymentCompleted;

public sealed class PaymentCompletedEventHandler : IEventHandler<PaymentCompletedEvent>
{
    private readonly IReservationRepository _reservationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PaymentCompletedEventHandler(IReservationRepository reservationRepository, IUnitOfWork unitOfWork)
    {
        _reservationRepository = reservationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task HandleAsync(PaymentCompletedEvent @event, Guid messageId, CancellationToken cancellationToken = default)
    {
        var reservation = await _reservationRepository.GetByIdAsync(@event.ReservationId, cancellationToken);
        if (reservation is null)
        {
            throw new ReservationNotFoundException(@event.ReservationId);
        }
        reservation.ConfirmReservation();
        _reservationRepository.Update(reservation);
        await _unitOfWork.CommitAsync(cancellationToken);
    }
}

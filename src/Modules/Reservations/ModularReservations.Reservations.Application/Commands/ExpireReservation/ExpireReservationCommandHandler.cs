using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Application.Interfaces;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Shared.Interfaces.Command;

namespace ModularReservations.Reservations.Application.Commands.ExpireReservation;

public sealed class ExpireReservationCommandHandler : ICommandHandler<ExpireReservationCommand>
{
    private readonly IReservationRepository _reservationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ExpireReservationCommandHandler(IReservationRepository reservationRepository, TimeProvider timeProvider, IUnitOfWork unitOfWork)
    {
        _reservationRepository = reservationRepository;
        _timeProvider = timeProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task HandleAsync(ExpireReservationCommand command, CancellationToken cancellationToken = default)
    {
        var reservation = await _reservationRepository.GetByIdAsync(command.ReservationId, cancellationToken);
        if (reservation is null)
        {
            throw new ReservationNotFoundException(command.ReservationId);
        }
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        reservation.ExpireReservation(now);
        _reservationRepository.Update(reservation);
        await _unitOfWork.CommitAsync(cancellationToken);
    }
}

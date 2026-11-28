using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Application.Interfaces;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Shared.Interfaces.Command;

namespace ModularReservations.Reservations.Application.Commands.ReserveSeat;

public sealed class ReserveSeatCommandHandler : ICommandHandler<ReserveSeatCommand>
{
    private readonly IScreeningRepository _screeningRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ReserveSeatCommandHandler(IScreeningRepository screeningRepository, TimeProvider timeProvider, IUnitOfWork unitOfWork)
    {
        _screeningRepository = screeningRepository;
        _timeProvider = timeProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task HandleAsync(ReserveSeatCommand command, CancellationToken cancellationToken = default)
    {
        var screening = await _screeningRepository.GetByIdAsync(command.ScreeningId, cancellationToken);
        if (screening is null)
        {
            throw new ScreeningNotFoundException(command.ScreeningId);
        }
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        screening.ReserveSeat(command.SeatId, command.UserId, now, command.ReservationId);
        _screeningRepository.Update(screening);
        await _unitOfWork.CommitAsync(cancellationToken);
    }
}



using ModularReservations.Payments.Domain.Aggregates;
using ModularReservations.Payments.Domain.Interfaces.Repositories;
using ModularReservations.Shared.Interfaces.Command;
using ModularReservations.Shared.UnitOfWorks;

namespace ModularReservations.Payments.Application.Commands.InitializePayment;

public class InitializePaymentCommandHandler : ICommandHandler<InitializePaymentCommand>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public InitializePaymentCommandHandler(IPaymentRepository paymentRepository, IUnitOfWork unitOfWork)
    {
        _paymentRepository = paymentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task HandleAsync(InitializePaymentCommand command, CancellationToken cancellationToken = default)
    {
        var payment = Payment.Create(command.PaymentMethod, command.Amount, command.CreatedDate, command.ReservationId,
            command.Currency, command.UserId);
        await _paymentRepository.AddAsync(payment, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

    }
}

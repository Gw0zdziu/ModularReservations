using ModularReservations.Payments.Application.Exceptions;
using ModularReservations.Payments.Domain.Interfaces.Repositories;
using ModularReservations.Shared.Interfaces.Command;
using ModularReservations.Shared.UnitOfWorks;

namespace ModularReservations.Payments.Application.Commands.ProcessPayment;

public class ProcessPaymentCommandHandler : ICommandHandler<ProcessPaymentCommand>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ProcessPaymentCommandHandler(IPaymentRepository paymentRepository, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _paymentRepository = paymentRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task HandleAsync(ProcessPaymentCommand command, CancellationToken cancellationToken = default)
    {
        var payment = await _paymentRepository.GetByIdAsync(command.PaymentId, cancellationToken);
        if (payment is null)
        {
            throw new PaymentNotFoundException(command.PaymentId);
        }

        if (command.IsCompleted)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            payment.CompletePayment(now);
        }
        else
        {
            payment.DeclinePayment();
        }
        _paymentRepository.Update(payment);
        await _unitOfWork.CommitAsync(cancellationToken);
    }
}

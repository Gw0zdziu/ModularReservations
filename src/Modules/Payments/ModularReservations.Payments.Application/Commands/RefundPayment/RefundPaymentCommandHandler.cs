using ModularReservations.Payments.Application.Exceptions;
using ModularReservations.Payments.Domain.Aggregates;
using ModularReservations.Payments.Domain.Interfaces.Repositories;
using ModularReservations.Shared.Interfaces.Command;
using ModularReservations.Shared.UnitOfWorks;

namespace ModularReservations.Payments.Application.Commands.RefundPayment;

public class RefundPaymentCommandHandler : ICommandHandler<RefundPaymentCommand>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RefundPaymentCommandHandler(IPaymentRepository paymentRepository, IUnitOfWork unitOfWork)
    {
        _paymentRepository = paymentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task HandleAsync(RefundPaymentCommand command, CancellationToken cancellationToken = default)
    {
        var payment = await _paymentRepository.GetByIdAsync(command.PaymentId, cancellationToken);
        if (payment is null)
        {
            throw new PaymentNotFoundException(command.PaymentId);
        }
        payment.RefundPayment();
        _paymentRepository.Update(payment);
        await _unitOfWork.CommitAsync(cancellationToken);
    }
}

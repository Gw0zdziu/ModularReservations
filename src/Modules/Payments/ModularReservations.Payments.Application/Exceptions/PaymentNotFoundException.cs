using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Application.Exceptions;

public class PaymentNotFoundException(Guid paymentId) : AppException($"Payment {paymentId} not found")
{
    public Guid PaymentId { get; } = paymentId;
}

using ModularReservations.Payments.Domain.Statuses;
using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class InvalidPaymentStatusException(Guid paymentId, PaymentStatus actualStatus, PaymentStatus expectedStatus) : DomainException($"Payment {paymentId} must be in status {expectedStatus}, but is {actualStatus}.")
{

}

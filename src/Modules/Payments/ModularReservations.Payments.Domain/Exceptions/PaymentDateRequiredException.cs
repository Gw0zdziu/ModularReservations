using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class PaymentDateRequiredException() : DomainException("Payment date must be specified.")
{
}

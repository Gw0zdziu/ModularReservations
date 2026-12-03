using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class PaymentMethodRequiredException() : DomainException("Payment method cannot be null or empty.")
{

}

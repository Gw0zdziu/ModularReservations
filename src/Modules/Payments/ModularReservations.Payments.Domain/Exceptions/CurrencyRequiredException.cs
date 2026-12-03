using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class CurrencyRequiredException() : DomainException("Currency cannot be null or empty.")
{

}

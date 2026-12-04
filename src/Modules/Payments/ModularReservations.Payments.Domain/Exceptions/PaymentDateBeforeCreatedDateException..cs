using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Payments.Domain.Exceptions;

public sealed class PaymentDateBeforeCreatedDateException(DateTime now, DateTime createdDate) : DomainException($"Payment date {now:yyyy-MM-dd HH:mm:ss} UTC must be later than created time {createdDate:yyyy-MM-dd HH:mm:ss} UTC.")
{
}

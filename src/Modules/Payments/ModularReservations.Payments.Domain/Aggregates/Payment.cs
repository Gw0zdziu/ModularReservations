using System.Text.RegularExpressions;
using ModularReservations.Payments.Domain.Events.Payments;
using ModularReservations.Payments.Domain.Exceptions;
using ModularReservations.Payments.Domain.Statuses;
using ModularReservations.Shared.Aggregates;

namespace ModularReservations.Payments.Domain.Aggregates;

public class Payment : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid ReservationId { get; private set; }
    public Guid UserId { get; private set; }
    public string PaymentMethod { get; private set; }
    public DateTime CreatedDate { get; private set; }
    public DateTime? PaymentDate { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }
    public PaymentStatus Status { get; private set; }

    private Payment()
    {

    }

    public static Payment Create(string paymentMethod, decimal amount, DateTime createdDate, Guid reservationId, string currency, Guid userId)
    {
        if (reservationId == Guid.Empty)
        {
            throw new EmptyReservationIdException();
        }
        if (userId == Guid.Empty)
        {
            throw new EmptyUserIdException();
        }
        if (amount <= 0)
        {
            throw new AmountMustBePositiveException(amount);
        }
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new CurrencyRequiredException();
        }
        if (!Regex.IsMatch(currency, @"^[A-Z]{3,}$"))
        {
            throw new InvalidCurrencyFormatException(currency);
        }
        if (createdDate == default)
        {
            throw new CreatedDateRequiredException();
        }
        if (createdDate.Kind != DateTimeKind.Utc)
        {
            throw new CreatedDateNotUtcException(createdDate.Kind);
        }
        if (string.IsNullOrWhiteSpace(paymentMethod))
        {
            throw new PaymentMethodRequiredException();
        }
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            PaymentMethod = paymentMethod,
            CreatedDate = createdDate,
            PaymentDate = null,
            Amount = amount,
            ReservationId = reservationId,
            UserId = userId,
            Currency = currency,
            Status = PaymentStatus.Initiated
        };
        payment.AddEvent(new PaymentInitiatedEvent(payment.Id,paymentMethod, amount, createdDate, reservationId, currency, userId));
        return payment;
    }
}

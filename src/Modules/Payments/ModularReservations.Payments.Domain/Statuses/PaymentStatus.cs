namespace ModularReservations.Payments.Domain.Statuses;

public enum PaymentStatus
{
    Initiated = 1,
    Declined = 2,
    Completed = 3,
    Refunded = 4,
}

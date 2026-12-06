using ModularReservations.Payments.Domain.Aggregates;

namespace ModularReservations.Payments.Domain.Interfaces.Repositories;

public interface IPaymentRepository
{
    Task<Payment> GetByIdAsync(Guid paymentId);
    Task AddAsync(Payment payment);
    void Update(Payment payment);
}

using Microsoft.EntityFrameworkCore;
using ModularReservations.Payments.Domain.Aggregates;
using ModularReservations.Payments.Domain.Interfaces.Repositories;
using ModularReservations.Payments.Infrastructure.DbContextPayment;

namespace ModularReservations.Payments.Infrastructure.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly PaymentDbContext _dbContextPayment;

    public PaymentRepository(PaymentDbContext dbContextPayment)
    {
        _dbContextPayment = dbContextPayment;
    }

    public async Task<Payment?> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        return await _dbContextPayment.Payments.Where(x => x.Id == paymentId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken)
    {
        await _dbContextPayment.AddAsync(payment, cancellationToken);
    }

    public void Update(Payment payment)
    {
        _dbContextPayment.Update(payment);
    }
}

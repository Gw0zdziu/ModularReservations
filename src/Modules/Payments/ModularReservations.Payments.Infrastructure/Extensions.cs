using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModularReservations.Payments.Infrastructure.DbContextPayment;

namespace ModularReservations.Payments.Infrastructure;

public static class Extensions
{
    public static IServiceCollection AddPayments(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Payments")
                               ?? throw new InvalidOperationException("Connection string 'Payments' is missing.");
        services.AddDbContext<PaymentDbContext>(options => options.UseSqlServer(connectionString,
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "payments")));
        return services;
    }
}

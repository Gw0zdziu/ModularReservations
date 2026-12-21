using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModularReservations.Payments.Application.Commands.InitializePayment;
using ModularReservations.Payments.Application.Commands.ProcessPayment;
using ModularReservations.Payments.Application.Commands.RefundPayment;
using ModularReservations.Payments.Domain.Interfaces.Repositories;
using ModularReservations.Payments.Infrastructure.DbContextPayment;
using ModularReservations.Payments.Infrastructure.Repositories;
using ModularReservations.Shared.Interfaces.Command;

namespace ModularReservations.Payments.Infrastructure;

public static class Extensions
{
    public static IServiceCollection AddPayments(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Payments")
                               ?? throw new InvalidOperationException("Connection string 'Payments' is missing.");
        services.AddDbContext<PaymentDbContext>(options => options.UseSqlServer(connectionString,
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "payments")));
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<ICommandHandler<InitializePaymentCommand>, InitializePaymentCommandHandler>();
        services.AddScoped<ICommandHandler<ProcessPaymentCommand>, ProcessPaymentCommandHandler>();
        services.AddScoped<ICommandHandler<RefundPaymentCommand>, RefundPaymentCommandHandler>();
        return services;
    }
}

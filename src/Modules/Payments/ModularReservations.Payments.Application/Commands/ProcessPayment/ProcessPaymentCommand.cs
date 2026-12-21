using ModularReservations.Shared.Interfaces.Command;

namespace ModularReservations.Payments.Application.Commands.ProcessPayment;

public record ProcessPaymentCommand(Guid PaymentId, bool IsCompleted) : ICommand;

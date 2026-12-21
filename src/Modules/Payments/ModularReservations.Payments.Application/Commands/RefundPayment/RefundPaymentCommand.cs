using ModularReservations.Shared.Interfaces.Command;

namespace ModularReservations.Payments.Application.Commands.RefundPayment;

public record RefundPaymentCommand(Guid PaymentId) : ICommand;

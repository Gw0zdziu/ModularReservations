using ModularReservations.Shared.Interfaces.Command;

namespace ModularReservations.Payments.Application.Commands.InitializePayment;

public record InitializePaymentCommand(string PaymentMethod, decimal Amount, DateTime CreatedDate, Guid ReservationId, string Currency, Guid UserId) : ICommand;

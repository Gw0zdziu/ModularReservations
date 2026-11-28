namespace ModularReservations.Shared.Infrastructure.Messaging.Outbox;

public class OutboxMessage
{
    public Guid Id { get; set; }
    public required string Type { get; set; }
    public required string Content { get; set; }
    public DateTime OccurredOn { get; set; }
    public DateTime? ProcessedOn { get; set; }
    public int Attempts { get; set; }
    public int LimitAttempts { get; set; }
    public DateTime? ErrorDate { get; set; }
    public string? ErrorMessage { get; set; }
}

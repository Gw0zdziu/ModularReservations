using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularReservations.Shared.Exceptions;
using ModularReservations.Shared.Infrastructure.Exceptions;
using ModularReservations.Shared.Interfaces.Dispatcher;
using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Shared.Infrastructure.Messaging.Outbox;

public abstract class OutboxProcessor<TDbContext> : BackgroundService where TDbContext : DbContext
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IOptions<EventTypeOptions> _eventTypeOptions;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OutboxProcessor<TDbContext>> _logger;


    public OutboxProcessor(IServiceScopeFactory serviceScopeFactory, IOptions<EventTypeOptions> eventTypeOptions, TimeProvider timeProvider, ILogger<OutboxProcessor<TDbContext>> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _eventTypeOptions = eventTypeOptions;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var periodTimer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await periodTimer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
                var outboxMessages = await dbContext.Set<OutboxMessage>()
                    .Where(x => x.ProcessedOn == null && x.ErrorMessage == null)
                    .OrderBy(x => x.OccurredOn)
                    .Take(35)
                    .ToListAsync(stoppingToken);
                foreach (var outboxMessage in outboxMessages)
                {
                    try
                    {
                        await using var internalScope = _serviceScopeFactory.CreateAsyncScope();
                        var dispatcher = internalScope.ServiceProvider.GetRequiredService<IDispatcher>();
                        var types = _eventTypeOptions.Value.GetTypes(outboxMessage.Type);
                        var exceptions = new List<(string Module, Exception Exception)>();
                        foreach (var type in types)
                        {
                            try
                            {
                                var @event = (IEvent)JsonSerializer.Deserialize(outboxMessage.Content, type)!;
                                await dispatcher.PublishAsync(@event, outboxMessage.Id, stoppingToken);
                            }
                            catch (Exception ex) when (ex is (AppException or DomainException) and not ConcurrencyConflictException)
                            {
                                exceptions.Add((type.Assembly.GetName().Name!, ex));
                            }
                        }
                        var now = _timeProvider.GetUtcNow().UtcDateTime;
                        if (exceptions.Count != 0)
                        {
                            var errorMessages = new List<string>();
                            foreach (var (module, exception) in exceptions)
                            {
                                _logger.LogError(exception, "Handler failed in {Module} for outbox message {OutboxMessageId}: {Message}", module, outboxMessage.Id, exception.Message);
                                errorMessages.Add($"{module}: {exception.Message}");
                            }
                            outboxMessage.ErrorMessage = string.Join(";", errorMessages);
                            outboxMessage.ErrorDate = now;
                        }
                        else
                        {
                            outboxMessage.ProcessedOn = now;
                        }
                        await dbContext.SaveChangesAsync(stoppingToken);
                    }
                    catch (EventTypeNotFoundException ex)
                    {
                        _logger.LogError(ex, "Not found Type for message: {OutboxMessageId}: {Message}", outboxMessage.Id, ex.Message);
                        var now = _timeProvider.GetUtcNow().UtcDateTime;
                        outboxMessage.ErrorMessage = ex.Message;
                        outboxMessage.ErrorDate = now;
                        await dbContext.SaveChangesAsync(stoppingToken);
                    }
                    catch (Exception ex) when (ex is JsonException)
                    {
                        _logger.LogError(ex, "Deserialization failed: {Message}", ex.Message);
                        var now = _timeProvider.GetUtcNow().UtcDateTime;
                        outboxMessage.ErrorMessage = ex.Message;
                        outboxMessage.ErrorDate = now;
                        await dbContext.SaveChangesAsync(stoppingToken);
                    }
                    catch (Exception ex) when (ex is ConcurrencyConflictException)
                    {
                        outboxMessage.Attempts += 1;
                        _logger.LogError(ex, "Concurrency conflict while processing outbox message {OutboxMessageId}, attempt {Attempt}", outboxMessage.Id, outboxMessage.Attempts);
                        if (outboxMessage.Attempts >= outboxMessage.LimitAttempts)
                        {
                            var now = _timeProvider.GetUtcNow().UtcDateTime;
                            outboxMessage.ErrorMessage = ex.Message;
                            outboxMessage.ErrorDate = now;
                        }
                        await dbContext.SaveChangesAsync(stoppingToken);
                    }
                    catch (Exception ex) when (ex is AppException or DomainException)
                    {
                        _logger.LogWarning(ex, "Problem with message {OutboxMessageId}", outboxMessage.Id);
                        var now = _timeProvider.GetUtcNow().UtcDateTime;
                        outboxMessage.ErrorMessage = ex.Message;
                        outboxMessage.ErrorDate = now;
                        await dbContext.SaveChangesAsync(stoppingToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogWarning(ex, "Problem with message {OutboxMessageId}", outboxMessage.Id);
                        outboxMessage.Attempts += 1;
                        if (outboxMessage.Attempts >= outboxMessage.LimitAttempts)
                        {
                            var now = _timeProvider.GetUtcNow().UtcDateTime;
                            outboxMessage.ErrorMessage = ex.Message;
                            outboxMessage.ErrorDate = now;
                        }
                        await dbContext.SaveChangesAsync(stoppingToken);
                    }
                }
            }
            catch (Exception ex) when(ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error while processing outbox messages for {DbContext}", typeof(TDbContext).Name);

            }
        }
    }
}

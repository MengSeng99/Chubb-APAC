using Claims.Application.Common.Interfaces;
using Claims.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Claims.Infrastructure.Outbox;

public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";
    public int PollIntervalSeconds { get; set; } = 3;
    public int BatchSize { get; set; } = 20;
    public int MaxAttempts { get; set; } = 5;
}

/// <summary>
/// Polls the outbox table and processes pending integration events asynchronously.
/// This is a local substitute for a Kafka publisher: the publish step can be replaced by a
/// Kafka producer without changing the business transaction.
/// </summary>
public sealed class OutboxPublisher : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<OutboxOptions> _options;
    private readonly ILogger<OutboxPublisher> _logger;

    public OutboxPublisher(
        IServiceScopeFactory scopeFactory,
        IOptions<OutboxOptions> options,
        ILogger<OutboxPublisher> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, _options.Value.PollIntervalSeconds));
        _logger.LogInformation("Outbox publisher started. Polling every {Interval}.", interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var processed = await ProcessPendingAsync(stoppingToken);
                if (processed > 0)
                {
                    _logger.LogInformation("Outbox processed {Count} event(s).", processed);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox polling failed. Retrying after the poll interval.");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        var pending = await db.OutboxEvents
            .Where(e => e.ProcessedAtUtc == null && e.Attempts < _options.Value.MaxAttempts)
            .OrderBy(e => e.OccurredAtUtc)
            .Take(_options.Value.BatchSize)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
        {
            return 0;
        }

        var now = clock.UtcNow;

        foreach (var outboxEvent in pending)
        {
            try
            {
                var domainEvent = OutboxSerializer.Deserialize(outboxEvent.Type, outboxEvent.PayloadJson);
                if (domainEvent is null)
                {
                    // Unknown type: in a Kafka setup these are handled by other consumers.
                    outboxEvent.MarkProcessed(now);
                    continue;
                }

                var notification = NotificationFactory.Create(domainEvent, now);
                if (notification is not null)
                {
                    db.Notifications.Add(notification);
                }

                outboxEvent.MarkProcessed(now);
            }
            catch (Exception ex)
            {
                outboxEvent.MarkFailed(ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message);
                _logger.LogWarning(ex, "Failed to process outbox event {EventId} of type {Type}", outboxEvent.Id, outboxEvent.Type);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return pending.Count;
    }
}

namespace Claims.Domain.Events;

/// <summary>
/// Transactional outbox row. Written in the same transaction as the business change,
/// then published asynchronously by the background worker.
/// </summary>
public sealed class OutboxEvent
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Type { get; private set; } = string.Empty;
    public Guid? ClaimId { get; private set; }
    public string PayloadJson { get; private set; } = string.Empty;
    public DateTime OccurredAtUtc { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }

    private OutboxEvent()
    {
    }

    public static OutboxEvent Create(string type, Guid? claimId, string payloadJson, DateTime nowUtc) => new()
    {
        Type = type,
        ClaimId = claimId,
        PayloadJson = payloadJson,
        OccurredAtUtc = nowUtc
    };

    public void MarkProcessed(DateTime nowUtc)
    {
        ProcessedAtUtc = nowUtc;
        Attempts++;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = error;
    }
}

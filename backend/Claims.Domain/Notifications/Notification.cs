using Claims.Domain.Common;

namespace Claims.Domain.Notifications;

/// <summary>
/// In-app notification. Created by the outbox worker, not on the request thread,
/// which demonstrates asynchronous event handling end to end.
/// </summary>
public sealed class Notification : Entity
{
    private Notification()
    {
    }

    public Guid UserId { get; private set; }
    public Guid? ClaimId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public bool IsRead { get; private set; }

    public static Notification Create(Guid userId, Guid? claimId, string title, string message, DateTime nowUtc) => new()
    {
        UserId = userId,
        ClaimId = claimId,
        Title = title,
        Message = message,
        CreatedAtUtc = nowUtc,
        IsRead = false
    };

    public void MarkRead() => IsRead = true;
}

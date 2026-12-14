using Claims.Domain.Common;

namespace Claims.Domain.Claims;

public sealed class ClaimAssignment : Entity
{
    private ClaimAssignment()
    {
    }

    public Guid ClaimId { get; private set; }
    public Guid OfficerId { get; private set; }
    public Guid AssignedById { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public DateTime? UnassignedAtUtc { get; private set; }

    public bool IsActive => UnassignedAtUtc is null;

    internal static ClaimAssignment Create(
        Guid claimId,
        Guid officerId,
        Guid assignedById,
        DateTime nowUtc) => new()
        {
            ClaimId = claimId,
            OfficerId = officerId,
            AssignedById = assignedById,
            AssignedAtUtc = nowUtc
        };

    internal void End(DateTime nowUtc) => UnassignedAtUtc = nowUtc;
}

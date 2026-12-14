using Claims.Domain.Common;
using Claims.Domain.Enums;

namespace Claims.Domain.Claims;

public sealed class ClaimStatusHistory : Entity
{
    private ClaimStatusHistory()
    {
    }

    public Guid ClaimId { get; private set; }
    public ClaimStatus? FromStatus { get; private set; }
    public ClaimStatus ToStatus { get; private set; }
    public Guid ChangedById { get; private set; }
    public DateTime ChangedAtUtc { get; private set; }
    public string? Remarks { get; private set; }

    internal static ClaimStatusHistory Record(
        Guid claimId,
        ClaimStatus? fromStatus,
        ClaimStatus toStatus,
        Guid changedById,
        DateTime changedAtUtc,
        string? remarks) => new()
        {
            ClaimId = claimId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            ChangedById = changedById,
            ChangedAtUtc = changedAtUtc,
            Remarks = remarks
        };
}

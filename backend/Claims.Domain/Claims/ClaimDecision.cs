using Claims.Domain.Common;
using Claims.Domain.Enums;

namespace Claims.Domain.Claims;

public sealed class ClaimDecision : Entity
{
    private ClaimDecision()
    {
    }

    public Guid ClaimId { get; private set; }
    public Guid OfficerId { get; private set; }
    public DecisionType DecisionType { get; private set; }
    public decimal? ApprovedAmount { get; private set; }
    public string Remarks { get; private set; } = string.Empty;
    public DateTime DecidedAtUtc { get; private set; }

    internal static ClaimDecision Create(
        Guid claimId,
        Guid officerId,
        DecisionType decisionType,
        decimal? approvedAmount,
        string remarks,
        DateTime nowUtc) => new()
        {
            ClaimId = claimId,
            OfficerId = officerId,
            DecisionType = decisionType,
            ApprovedAmount = approvedAmount,
            Remarks = remarks.Trim(),
            DecidedAtUtc = nowUtc
        };
}

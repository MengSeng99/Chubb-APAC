using Claims.Domain.Common;
using Claims.Domain.Enums;
using Claims.Domain.Exceptions;

namespace Claims.Domain.Claims;

public sealed class ClaimAssessment : Entity
{
    private ClaimAssessment()
    {
    }

    public Guid ClaimId { get; private set; }
    public Guid OfficerId { get; private set; }
    public string DamageDescription { get; private set; } = string.Empty;
    public decimal AssessedAmount { get; private set; }
    public AssessmentRecommendation Recommendation { get; private set; }
    public string Remarks { get; private set; } = string.Empty;
    public DateTime AssessedAtUtc { get; private set; }

    internal static ClaimAssessment Create(
        Guid claimId,
        Guid officerId,
        string damageDescription,
        decimal assessedAmount,
        AssessmentRecommendation recommendation,
        string remarks,
        DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(damageDescription) || damageDescription.Trim().Length < 10)
        {
            throw new DomainException("The assessment must describe the damage (at least 10 characters).");
        }

        if (assessedAmount < 0)
        {
            throw new DomainException("The assessed amount cannot be negative.");
        }

        return new ClaimAssessment
        {
            ClaimId = claimId,
            OfficerId = officerId,
            DamageDescription = damageDescription.Trim(),
            AssessedAmount = assessedAmount,
            Recommendation = recommendation,
            Remarks = remarks?.Trim() ?? string.Empty,
            AssessedAtUtc = nowUtc
        };
    }
}

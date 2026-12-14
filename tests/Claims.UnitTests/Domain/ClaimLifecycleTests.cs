using Claims.Domain.Claims;
using Claims.Domain.Enums;
using Claims.Domain.Events;
using Claims.Domain.Exceptions;
using Xunit;

namespace Claims.UnitTests.Domain;

public sealed class ClaimLifecycleTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

    private static Claim NewClaim(decimal estimatedLoss = 10_000m, Guid? claimantId = null) => Claim.Create(
        "CLM-AU-2026-00001",
        claimantId ?? Guid.NewGuid(),
        MarketCode.AU,
        ClaimType.Motor,
        Now.AddDays(-1),
        Now,
        "Rear bumper damaged in a low-speed car park collision.",
        "Sydney NSW",
        estimatedLoss);

    [Fact]
    public void Create_starts_in_submitted_status_with_history_and_event()
    {
        var claim = NewClaim();

        Assert.Equal(ClaimStatus.Submitted, claim.Status);
        Assert.Single(claim.StatusHistory);
        Assert.Null(claim.StatusHistory.Single().FromStatus);
        Assert.Equal(ClaimStatus.Submitted, claim.StatusHistory.Single().ToStatus);
        Assert.Contains(claim.DomainEvents, e => e is ClaimSubmittedDomainEvent);
        Assert.Equal(Now, claim.CreatedAtUtc);
    }

    [Fact]
    public void Create_rejects_future_incident_date()
    {
        var exception = Assert.ThrowsAny<DomainException>(() => Claim.Create(
            "CLM-AU-2026-00002", Guid.NewGuid(), MarketCode.AU, ClaimType.Property,
            Now.AddDays(2), Now, "Storm damage to the roof and ceiling.", "Brisbane QLD", 5000m));

        Assert.Contains("future", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Create_rejects_short_description()
    {
        Assert.ThrowsAny<DomainException>(() => Claim.Create(
            "CLM-AU-2026-00003", Guid.NewGuid(), MarketCode.AU, ClaimType.Motor,
            Now.AddDays(-1), Now, "Crash", "Sydney", 1000m));
    }

    [Fact]
    public void Assign_moves_submitted_claim_to_under_review_and_records_history()
    {
        var claim = NewClaim();
        var officerId = Guid.NewGuid();

        claim.Assign(officerId, officerId, Now.AddHours(1));

        Assert.Equal(officerId, claim.AssignedOfficerId);
        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
        Assert.Equal(2, claim.StatusHistory.Count);
        Assert.Contains(claim.DomainEvents, e => e is ClaimAssignedDomainEvent);
        Assert.Contains(claim.DomainEvents, e => e is ClaimStatusChangedDomainEvent);
        Assert.Single(claim.Assignments);
    }

    [Fact]
    public void Requesting_information_requires_review_and_moves_status()
    {
        var claim = NewClaim();
        var officerId = Guid.NewGuid();

        Assert.ThrowsAny<DomainException>(() =>
            claim.RequestInformation(officerId, "Please upload photos of the damage.", Now));

        claim.Assign(officerId, officerId, Now.AddHours(1));
        claim.RequestInformation(officerId, "Please upload photos of the damage.", Now.AddHours(2));

        Assert.Equal(ClaimStatus.InformationRequired, claim.Status);
        Assert.Single(claim.InformationRequests);
        Assert.Equal(InformationRequestStatus.Pending, claim.InformationRequests.Single().Status);
    }

    [Fact]
    public void Only_the_claimant_can_answer_an_information_request()
    {
        var claimantId = Guid.NewGuid();
        var claim = NewClaim(claimantId: claimantId);
        var officerId = Guid.NewGuid();

        claim.Assign(officerId, officerId, Now.AddHours(1));
        claim.RequestInformation(officerId, "Please upload photos of the damage.", Now.AddHours(2));
        var requestId = claim.InformationRequests.Single().Id;

        Assert.ThrowsAny<DomainException>(() =>
            claim.RespondToInformation(requestId, officerId, "Officer trying to answer.", Now.AddHours(3)));

        claim.RespondToInformation(requestId, claimantId, "Photos uploaded as requested.", Now.AddHours(3));

        Assert.Equal(InformationRequestStatus.Responded, claim.InformationRequests.Single().Status);
        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
    }

    [Fact]
    public void Assessment_moves_claim_to_assessment_status()
    {
        var claim = NewClaim();
        var officerId = Guid.NewGuid();
        claim.Assign(officerId, officerId, Now.AddHours(1));

        var assessment = claim.RecordAssessment(
            officerId, "Panel damage consistent with the reported collision.", 8_500m,
            AssessmentRecommendation.Approve, "Quote verified.", Now.AddHours(2));

        Assert.Equal(ClaimStatus.Assessment, claim.Status);
        Assert.Equal(8_500m, assessment.AssessedAmount);
        Assert.Single(claim.Assessments);
    }

    [Fact]
    public void Decision_requires_an_assessment()
    {
        var claim = NewClaim();
        var officerId = Guid.NewGuid();
        claim.Assign(officerId, officerId, Now.AddHours(1));

        // Under review: not an assessment status at all.
        Assert.ThrowsAny<DomainException>(() =>
            claim.RecordDecision(officerId, DecisionType.Approved, 5000m, "Too early.", Now.AddHours(2)));
    }

    [Fact]
    public void Approved_amount_cannot_exceed_estimated_loss()
    {
        var claim = NewClaim(estimatedLoss: 5000m);
        var officerId = Guid.NewGuid();
        claim.Assign(officerId, officerId, Now.AddHours(1));
        claim.RecordAssessment(officerId, "Damage verified by the surveyor.", 4000m, AssessmentRecommendation.Approve, "", Now.AddHours(2));

        Assert.ThrowsAny<DomainException>(() =>
            claim.RecordDecision(officerId, DecisionType.Approved, 9000m, "Over the estimate.", Now.AddHours(3)));
    }

    [Fact]
    public void Approval_requires_positive_amount_and_records_decision()
    {
        var claim = NewClaim(estimatedLoss: 5000m);
        var officerId = Guid.NewGuid();
        claim.Assign(officerId, officerId, Now.AddHours(1));
        claim.RecordAssessment(officerId, "Damage verified by the surveyor.", 4000m, AssessmentRecommendation.Approve, "", Now.AddHours(2));

        Assert.ThrowsAny<DomainException>(() =>
            claim.RecordDecision(officerId, DecisionType.Approved, null, "No amount.", Now.AddHours(3)));

        claim.RecordDecision(officerId, DecisionType.Approved, 4000m, "Approved at assessed amount.", Now.AddHours(3));

        Assert.Equal(ClaimStatus.Approved, claim.Status);
        Assert.Equal(4000m, claim.ApprovedAmount);
        Assert.Single(claim.Decisions);
    }

    [Fact]
    public void Rejection_clears_approved_amount()
    {
        var claim = NewClaim(estimatedLoss: 5000m);
        var officerId = Guid.NewGuid();
        claim.Assign(officerId, officerId, Now.AddHours(1));
        claim.RecordAssessment(officerId, "No evidence of the reported damage.", 0m, AssessmentRecommendation.Reject, "", Now.AddHours(2));

        claim.RecordDecision(officerId, DecisionType.Rejected, 1000m, "Not covered by the policy.", Now.AddHours(3));

        Assert.Equal(ClaimStatus.Rejected, claim.Status);
        Assert.Null(claim.ApprovedAmount);
    }

    [Fact]
    public void Settlement_requires_approved_claim_and_cannot_exceed_approval()
    {
        var claim = NewClaim(estimatedLoss: 5000m);
        var officerId = Guid.NewGuid();

        Assert.ThrowsAny<DomainException>(() =>
            claim.Settle(officerId, 1000m, Now, null, Now));

        claim.Assign(officerId, officerId, Now.AddHours(1));
        claim.RecordAssessment(officerId, "Damage verified by the surveyor.", 4000m, AssessmentRecommendation.Approve, "", Now.AddHours(2));
        claim.RecordDecision(officerId, DecisionType.Approved, 4000m, "Approved at assessed amount.", Now.AddHours(3));

        Assert.ThrowsAny<DomainException>(() =>
            claim.Settle(officerId, 4500m, Now.AddHours(4), null, Now.AddHours(4)));

        claim.Settle(officerId, 4000m, Now.AddHours(4), "Paid to repairer.", Now.AddHours(4));

        Assert.Equal(ClaimStatus.Settled, claim.Status);
        Assert.Equal(4000m, claim.SettlementAmount);
        Assert.Equal(Now.AddHours(4), claim.SettlementDateUtc);
    }

    [Fact]
    public void Closed_claim_rejects_further_workflow_changes()
    {
        var claim = NewClaim(estimatedLoss: 5000m);
        var officerId = Guid.NewGuid();
        claim.Assign(officerId, officerId, Now.AddHours(1));
        claim.RecordAssessment(officerId, "Damage verified by the surveyor.", 4000m, AssessmentRecommendation.Approve, "", Now.AddHours(2));
        claim.RecordDecision(officerId, DecisionType.Approved, 4000m, "Approved at assessed amount.", Now.AddHours(3));
        claim.Settle(officerId, 4000m, Now.AddHours(4), null, Now.AddHours(4));

        Assert.ThrowsAny<DomainException>(() =>
            claim.Assign(Guid.NewGuid(), officerId, Now.AddHours(5)));
        Assert.ThrowsAny<DomainException>(() => claim.RequestInformation(officerId, "Any further documents?", Now.AddHours(5)));
    }

    [Fact]
    public void Every_status_change_is_written_to_history()
    {
        var claimantId = Guid.NewGuid();
        var claim = NewClaim(claimantId: claimantId);
        var officerId = Guid.NewGuid();

        claim.Assign(officerId, officerId, Now.AddHours(1));
        claim.RequestInformation(officerId, "Please upload photos of the damage.", Now.AddHours(2));
        claim.RespondToInformation(claim.InformationRequests.Single().Id, claimantId, "Photos uploaded.", Now.AddHours(3));
        claim.RecordAssessment(officerId, "Damage verified by the surveyor.", 9000m, AssessmentRecommendation.Approve, "", Now.AddHours(4));
        claim.RecordDecision(officerId, DecisionType.Approved, 9000m, "Approved at assessed amount.", Now.AddHours(5));
        claim.Settle(officerId, 9000m, Now.AddHours(6), null, Now.AddHours(6));

        var expected = new[]
        {
            ClaimStatus.Submitted, ClaimStatus.UnderReview, ClaimStatus.InformationRequired,
            ClaimStatus.UnderReview, ClaimStatus.Assessment, ClaimStatus.Approved, ClaimStatus.Settled
        };

        Assert.Equal(expected.Length, claim.StatusHistory.Count);
        Assert.Equal(expected, claim.StatusHistory.OrderBy(h => h.ChangedAtUtc).Select(h => h.ToStatus));
    }
}

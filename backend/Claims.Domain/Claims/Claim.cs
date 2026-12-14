using Claims.Domain.Common;
using Claims.Domain.Enums;
using Claims.Domain.Events;
using Claims.Domain.Exceptions;

namespace Claims.Domain.Claims;

/// <summary>
/// Claim aggregate root. All lifecycle changes go through this type so that
/// validation, status history and domain events cannot be bypassed.
/// </summary>
public sealed class Claim : Entity
{
    private readonly List<ClaimStatusHistory> _statusHistory = new();
    private readonly List<ClaimDocument> _documents = new();
    private readonly List<ClaimAssignment> _assignments = new();
    private readonly List<ClaimAssessment> _assessments = new();
    private readonly List<ClaimDecision> _decisions = new();
    private readonly List<InformationRequest> _informationRequests = new();

    private Claim()
    {
    }

    public string ClaimNumber { get; private set; } = string.Empty;
    public Guid ClaimantId { get; private set; }
    public MarketCode Market { get; private set; }
    public ClaimType ClaimType { get; private set; }
    public DateTime IncidentDateUtc { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string Location { get; private set; } = string.Empty;
    public ClaimStatus Status { get; private set; }
    public decimal EstimatedLoss { get; private set; }
    public decimal? ApprovedAmount { get; private set; }
    public decimal? SettlementAmount { get; private set; }
    public DateTime? SettlementDateUtc { get; private set; }
    public Guid? AssignedOfficerId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>SQL Server rowversion. Used as an optimistic concurrency token.</summary>
    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<ClaimStatusHistory> StatusHistory => _statusHistory.AsReadOnly();
    public IReadOnlyCollection<ClaimDocument> Documents => _documents.AsReadOnly();
    public IReadOnlyCollection<ClaimAssignment> Assignments => _assignments.AsReadOnly();
    public IReadOnlyCollection<ClaimAssessment> Assessments => _assessments.AsReadOnly();
    public IReadOnlyCollection<ClaimDecision> Decisions => _decisions.AsReadOnly();
    public IReadOnlyCollection<InformationRequest> InformationRequests => _informationRequests.AsReadOnly();

    public static Claim Create(
        string claimNumber,
        Guid claimantId,
        MarketCode market,
        ClaimType claimType,
        DateTime incidentDateUtc,
        DateTime nowUtc,
        string description,
        string location,
        decimal estimatedLoss)
    {
        if (string.IsNullOrWhiteSpace(claimNumber))
        {
            throw new DomainException("A claim number is required.");
        }

        if (claimantId == Guid.Empty)
        {
            throw new DomainException("A claimant is required.");
        }

        if (incidentDateUtc > nowUtc.AddMinutes(5))
        {
            throw new DomainException("The incident date cannot be in the future.");
        }

        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length < 10)
        {
            throw new DomainException("The incident description must be at least 10 characters long.");
        }

        if (description.Trim().Length > 2000)
        {
            throw new DomainException("The incident description cannot exceed 2000 characters.");
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            throw new DomainException("The incident location is required.");
        }

        if (estimatedLoss < 0)
        {
            throw new DomainException("The estimated loss cannot be negative.");
        }

        if (estimatedLoss > 100_000_000m)
        {
            throw new DomainException("The estimated loss is out of the supported range.");
        }

        var claim = new Claim
        {
            ClaimNumber = claimNumber.Trim(),
            ClaimantId = claimantId,
            Market = market,
            ClaimType = claimType,
            IncidentDateUtc = DateTime.SpecifyKind(incidentDateUtc, DateTimeKind.Utc),
            Description = description.Trim(),
            Location = location.Trim(),
            Status = ClaimStatus.Submitted,
            EstimatedLoss = Math.Round(estimatedLoss, 2),
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

        claim._statusHistory.Add(
            ClaimStatusHistory.Record(claim.Id, null, ClaimStatus.Submitted, claimantId, nowUtc, "Claim submitted by claimant"));
        claim.AddDomainEvent(new ClaimSubmittedDomainEvent(claim.Id, claim.ClaimNumber, claimantId, nowUtc));

        return claim;
    }

    /// <summary>Assigns (or reassigns) a claim. Picking up a submitted claim starts the review.</summary>
    public void Assign(Guid officerId, Guid assignedById, DateTime nowUtc)
    {
        if (officerId == Guid.Empty)
        {
            throw new DomainException("An officer is required for assignment.");
        }

        if (Status is ClaimStatus.Rejected or ClaimStatus.Settled)
        {
            throw new DomainException("A closed claim cannot be assigned.");
        }

        if (AssignedOfficerId == officerId)
        {
            throw new DomainException("The claim is already assigned to this officer.");
        }

        var active = _assignments.FirstOrDefault(a => a.IsActive);
        active?.End(nowUtc);

        _assignments.Add(ClaimAssignment.Create(Id, officerId, assignedById, nowUtc));
        AssignedOfficerId = officerId;
        UpdatedAtUtc = nowUtc;
        AddDomainEvent(new ClaimAssignedDomainEvent(Id, ClaimNumber, officerId, assignedById, nowUtc));

        if (Status == ClaimStatus.Submitted)
        {
            TransitionTo(ClaimStatus.UnderReview, assignedById, nowUtc, "Claim picked up by claims officer");
        }
    }

    public void RequestInformation(Guid requestedById, string question, DateTime nowUtc)
    {
        EnsureStatus(ClaimStatus.UnderReview, ClaimStatus.Assessment);

        var request = InformationRequest.Create(Id, requestedById, question, nowUtc);
        _informationRequests.Add(request);
        UpdatedAtUtc = nowUtc;

        AddDomainEvent(new InformationRequestedDomainEvent(Id, request.Id, ClaimantId, nowUtc));
        TransitionTo(ClaimStatus.InformationRequired, requestedById, nowUtc, "Additional information requested from claimant");
    }

    public void RespondToInformation(Guid requestId, Guid respondedById, string response, DateTime nowUtc)
    {
        if (Status != ClaimStatus.InformationRequired)
        {
            throw new DomainException("The claim is not waiting for information.");
        }

        if (respondedById != ClaimantId)
        {
            throw new DomainException("Only the claimant can answer an information request.");
        }

        var request = _informationRequests.FirstOrDefault(r => r.Id == requestId)
            ?? throw new DomainException("Information request not found on this claim.");

        request.Respond(respondedById, response, nowUtc);
        UpdatedAtUtc = nowUtc;

        AddDomainEvent(new InformationProvidedDomainEvent(Id, request.Id, ClaimantId, nowUtc));

        if (_informationRequests.All(r => r.Status == InformationRequestStatus.Responded))
        {
            TransitionTo(ClaimStatus.UnderReview, respondedById, nowUtc, "Claimant provided the requested information");
        }
    }

    public ClaimAssessment RecordAssessment(
        Guid officerId,
        string damageDescription,
        decimal assessedAmount,
        AssessmentRecommendation recommendation,
        string remarks,
        DateTime nowUtc)
    {
        EnsureStatus(ClaimStatus.UnderReview, ClaimStatus.Assessment);

        var existing = _assessments.FirstOrDefault();
        if (existing is not null && existing.AssessedAmount == Math.Round(assessedAmount, 2)
            && existing.Recommendation == recommendation
            && existing.DamageDescription == damageDescription?.Trim())
        {
            throw new DomainException("An identical assessment has already been recorded. Update the assessment or continue to a decision.");
        }

        var assessment = ClaimAssessment.Create(Id, officerId, damageDescription ?? string.Empty, Math.Round(assessedAmount, 2), recommendation, remarks ?? string.Empty, nowUtc);
        _assessments.Add(assessment);
        UpdatedAtUtc = nowUtc;

        if (Status == ClaimStatus.UnderReview)
        {
            TransitionTo(ClaimStatus.Assessment, officerId, nowUtc, "Assessment started");
        }

        return assessment;
    }

    public ClaimDecision RecordDecision(
        Guid officerId,
        DecisionType decisionType,
        decimal? approvedAmount,
        string remarks,
        DateTime nowUtc)
    {
        EnsureStatus(ClaimStatus.Assessment);

        if (_assessments.Count == 0)
        {
            throw new DomainException("A decision requires a recorded assessment.");
        }

        if (string.IsNullOrWhiteSpace(remarks) || remarks.Trim().Length < 5)
        {
            throw new DomainException("A decision requires remarks (at least 5 characters).");
        }

        if (decisionType == DecisionType.Approved)
        {
            if (approvedAmount is null or <= 0)
            {
                throw new DomainException("An approved decision requires an approved amount greater than zero.");
            }

            if (approvedAmount > EstimatedLoss)
            {
                throw new DomainException("The approved amount cannot exceed the estimated loss.");
            }

            approvedAmount = Math.Round(approvedAmount.Value, 2);
            ApprovedAmount = approvedAmount;
            TransitionTo(ClaimStatus.Approved, officerId, nowUtc, remarks.Trim());
        }
        else
        {
            ApprovedAmount = null;
            TransitionTo(ClaimStatus.Rejected, officerId, nowUtc, remarks.Trim());
        }

        var decision = ClaimDecision.Create(Id, officerId, decisionType, approvedAmount, remarks, nowUtc);
        _decisions.Add(decision);
        AddDomainEvent(new ClaimDecisionRecordedDomainEvent(Id, ClaimNumber, ClaimantId, decisionType, approvedAmount, nowUtc));

        return decision;
    }

    public void Settle(Guid officerId, decimal settlementAmount, DateTime settlementDateUtc, string? remarks, DateTime nowUtc)
    {
        EnsureStatus(ClaimStatus.Approved);

        if (ApprovedAmount is null or <= 0)
        {
            throw new DomainException("Only a claim with an approved amount can be settled.");
        }

        if (settlementAmount <= 0)
        {
            throw new DomainException("The settlement amount must be greater than zero.");
        }

        if (settlementAmount > ApprovedAmount)
        {
            throw new DomainException("The settlement amount cannot exceed the approved amount.");
        }

        if (settlementDateUtc > nowUtc)
        {
            throw new DomainException("The settlement date cannot be in the future.");
        }

        var decidedAt = _decisions.FirstOrDefault()?.DecidedAtUtc;
        if (decidedAt is not null && settlementDateUtc.Date < decidedAt.Value.Date)
        {
            throw new DomainException("The settlement date cannot be before the decision date.");
        }

        SettlementAmount = Math.Round(settlementAmount, 2);
        SettlementDateUtc = DateTime.SpecifyKind(settlementDateUtc, DateTimeKind.Utc);
        TransitionTo(ClaimStatus.Settled, officerId, nowUtc, remarks ?? $"Claim settled for {SettlementAmount:0.00}");
        AddDomainEvent(new ClaimSettledDomainEvent(Id, ClaimNumber, ClaimantId, SettlementAmount.Value, nowUtc));
    }

    public ClaimDocument AddDocument(
        string fileName,
        string storagePath,
        string contentType,
        long sizeBytes,
        Guid uploadedById,
        DateTime nowUtc)
    {
        if (Status is ClaimStatus.Rejected or ClaimStatus.Settled)
        {
            throw new DomainException("Documents cannot be added to a closed claim.");
        }

        var document = ClaimDocument.Create(Id, fileName, storagePath, contentType, sizeBytes, uploadedById, nowUtc);
        _documents.Add(document);
        UpdatedAtUtc = nowUtc;
        return document;
    }

    private void EnsureStatus(params ClaimStatus[] allowed)
    {
        if (!allowed.Contains(Status))
        {
            throw new InvalidStatusTransitionException(
                Status.ToString(),
                "the requested action",
                $"This action is only allowed while the claim is in: {string.Join(", ", allowed)}.");
        }
    }

    private void TransitionTo(ClaimStatus to, Guid changedById, DateTime nowUtc, string? remarks)
    {
        if (!ClaimStatusRules.CanTransition(Status, to))
        {
            throw new InvalidStatusTransitionException(
                Status.ToString(),
                to.ToString(),
                $"Allowed next statuses: {string.Join(", ", ClaimStatusRules.NextStatuses(Status))}.");
        }

        var from = Status;
        Status = to;
        UpdatedAtUtc = nowUtc;
        _statusHistory.Add(ClaimStatusHistory.Record(Id, from, to, changedById, nowUtc, remarks));
        AddDomainEvent(new ClaimStatusChangedDomainEvent(Id, ClaimNumber, ClaimantId, from, to, changedById, nowUtc));
    }
}

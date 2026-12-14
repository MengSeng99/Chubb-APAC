using Claims.Domain.Enums;

namespace Claims.Domain.Events;

/// <summary>Marker for domain events. Persistence converts these to outbox rows.</summary>
public interface IDomainEvent
{
    DateTime OccurredAtUtc { get; }
}

public sealed record ClaimSubmittedDomainEvent(
    Guid ClaimId,
    string ClaimNumber,
    Guid ClaimantId,
    DateTime OccurredAtUtc) : IDomainEvent;

public sealed record ClaimAssignedDomainEvent(
    Guid ClaimId,
    string ClaimNumber,
    Guid OfficerId,
    Guid AssignedById,
    DateTime OccurredAtUtc) : IDomainEvent;

public sealed record ClaimStatusChangedDomainEvent(
    Guid ClaimId,
    string ClaimNumber,
    Guid ClaimantId,
    ClaimStatus FromStatus,
    ClaimStatus ToStatus,
    Guid ChangedById,
    DateTime OccurredAtUtc) : IDomainEvent;

public sealed record InformationRequestedDomainEvent(
    Guid ClaimId,
    Guid InformationRequestId,
    Guid ClaimantId,
    DateTime OccurredAtUtc) : IDomainEvent;

public sealed record InformationProvidedDomainEvent(
    Guid ClaimId,
    Guid InformationRequestId,
    Guid ClaimantId,
    DateTime OccurredAtUtc) : IDomainEvent;

public sealed record ClaimDecisionRecordedDomainEvent(
    Guid ClaimId,
    string ClaimNumber,
    Guid ClaimantId,
    DecisionType DecisionType,
    decimal? ApprovedAmount,
    DateTime OccurredAtUtc) : IDomainEvent;

public sealed record ClaimSettledDomainEvent(
    Guid ClaimId,
    string ClaimNumber,
    Guid ClaimantId,
    decimal SettlementAmount,
    DateTime OccurredAtUtc) : IDomainEvent;

using Claims.Domain.Events;
using Claims.Domain.Notifications;

namespace Claims.Infrastructure.Outbox;

/// <summary>
/// Maps a domain event to a claimant- or officer-facing notification. In a production system
/// this is where email/SMS gateways or downstream consumers would plug in.
/// </summary>
public static class NotificationFactory
{
    public static Notification? Create(IDomainEvent domainEvent, DateTime nowUtc) => domainEvent switch
    {
        ClaimSubmittedDomainEvent e => Notification.Create(
            e.ClaimantId,
            e.ClaimId,
            "Claim received",
            $"We received claim {e.ClaimNumber}. A claims officer will review it shortly.",
            nowUtc),

        ClaimAssignedDomainEvent e => Notification.Create(
            e.OfficerId,
            e.ClaimId,
            "New claim assigned",
            $"Claim {e.ClaimNumber} is now assigned to you.",
            nowUtc),

        ClaimStatusChangedDomainEvent e => Notification.Create(
            e.ClaimantId,
            e.ClaimId,
            "Claim status updated",
            $"Claim {e.ClaimNumber} moved from {e.FromStatus} to {e.ToStatus}.",
            nowUtc),

        InformationRequestedDomainEvent e => Notification.Create(
            e.ClaimantId,
            e.ClaimId,
            "Action needed",
            "A claims officer asked for more information about your claim. Please open the claim to respond.",
            nowUtc),

        InformationProvidedDomainEvent e => Notification.Create(
            e.ClaimantId,
            e.ClaimId,
            "Information received",
            "Thank you. Your response was received and the review continues.",
            nowUtc),

        ClaimDecisionRecordedDomainEvent e => Notification.Create(
            e.ClaimantId,
            e.ClaimId,
            e.DecisionType == Domain.Enums.DecisionType.Approved ? "Claim approved" : "Claim rejected",
            e.DecisionType == Domain.Enums.DecisionType.Approved
                ? $"Claim {e.ClaimNumber} was approved for {e.ApprovedAmount:0.00}."
                : $"Claim {e.ClaimNumber} was rejected. Please open the claim for the officer's remarks.",
            nowUtc),

        ClaimSettledDomainEvent e => Notification.Create(
            e.ClaimantId,
            e.ClaimId,
            "Claim settled",
            $"Claim {e.ClaimNumber} was settled for {e.SettlementAmount:0.00}.",
            nowUtc),

        _ => null
    };
}

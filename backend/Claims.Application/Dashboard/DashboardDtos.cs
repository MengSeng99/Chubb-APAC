using Claims.Application.Claims.Dtos;
using Claims.Domain.Enums;

namespace Claims.Application.Dashboard;

public sealed record DashboardFilter(
    MarketCode? Market = null,
    ClaimType? ClaimType = null,
    DateTime? CreatedFromUtc = null,
    DateTime? CreatedToUtc = null);

public sealed record DashboardSummaryDto(
    int TotalClaims,
    int ActiveClaims,
    int AwaitingInformation,
    int AwaitingAssessment,
    int ApprovedClaims,
    int RejectedClaims,
    int SettledClaims,
    decimal OutstandingEstimatedExposure,
    decimal ApprovedButUnsettledExposure,
    decimal SettledAmount,
    int ProcessedEvents,
    int PendingEvents,
    DateTime AsOfUtc);

public sealed record OfficerWorkloadDto(
    Guid OfficerId,
    string OfficerName,
    MarketCode? Market,
    int ActiveClaims,
    int AwaitingInformation,
    int AwaitingAssessment,
    int ApprovedClaims,
    int SettledClaims,
    int TotalAssignedClaims,
    decimal ActiveEstimatedExposure);

public sealed record ClaimsByStatusDto(
    ClaimStatus Status,
    int Count,
    decimal EstimatedLoss,
    decimal ApprovedAmount,
    decimal SettledAmount);

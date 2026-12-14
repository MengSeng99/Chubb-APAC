using Claims.Domain.Enums;

namespace Claims.Application.Claims.Dtos;

public sealed record UserDto(Guid Id, string Email, string FullName, UserRole Role, MarketCode? Market);

public sealed record AuthResponseDto(string Token, DateTime ExpiresAtUtc, UserDto User);

public sealed record ClaimSummaryDto(
    Guid Id,
    string ClaimNumber,
    Guid ClaimantId,
    string ClaimantName,
    MarketCode Market,
    ClaimType ClaimType,
    ClaimStatus Status,
    DateTime IncidentDateUtc,
    decimal EstimatedLoss,
    decimal? ApprovedAmount,
    Guid? AssignedOfficerId,
    string? AssignedOfficerName,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ClaimStatusHistoryDto(
    ClaimStatus? FromStatus,
    ClaimStatus ToStatus,
    Guid ChangedById,
    string? ChangedByName,
    DateTime ChangedAtUtc,
    string? Remarks);

public sealed record ClaimDocumentDto(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    Guid UploadedById,
    string? UploadedByName,
    DateTime UploadedAtUtc);

public sealed record ClaimAssessmentDto(
    Guid Id,
    Guid OfficerId,
    string? OfficerName,
    string DamageDescription,
    decimal AssessedAmount,
    AssessmentRecommendation Recommendation,
    string Remarks,
    DateTime AssessedAtUtc);

public sealed record ClaimDecisionDto(
    Guid Id,
    Guid OfficerId,
    string? OfficerName,
    DecisionType DecisionType,
    decimal? ApprovedAmount,
    string Remarks,
    DateTime DecidedAtUtc);

public sealed record InformationRequestDto(
    Guid Id,
    string Question,
    Guid RequestedById,
    string? RequestedByName,
    DateTime RequestedAtUtc,
    string? Response,
    DateTime? RespondedAtUtc,
    InformationRequestStatus Status);

public sealed record ClaimDetailDto(
    Guid Id,
    string ClaimNumber,
    Guid ClaimantId,
    string ClaimantName,
    MarketCode Market,
    ClaimType ClaimType,
    ClaimStatus Status,
    DateTime IncidentDateUtc,
    string Description,
    string Location,
    decimal EstimatedLoss,
    decimal? ApprovedAmount,
    decimal? SettlementAmount,
    DateTime? SettlementDateUtc,
    Guid? AssignedOfficerId,
    string? AssignedOfficerName,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    string RowVersion,
    IReadOnlyList<string> AllowedActions,
    IReadOnlyList<ClaimStatusHistoryDto> StatusHistory,
    IReadOnlyList<ClaimDocumentDto> Documents,
    IReadOnlyList<ClaimAssessmentDto> Assessments,
    IReadOnlyList<ClaimDecisionDto> Decisions,
    IReadOnlyList<InformationRequestDto> InformationRequests);

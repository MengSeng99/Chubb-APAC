using Claims.Application.Claims;
using Claims.Application.Claims.Commands;
using Claims.Application.Claims.Dtos;
using Claims.Application.Claims.Queries;
using Claims.Application.Common.Models;
using Claims.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Claims.API.Controllers;

[ApiController]
[Route("api/claims")]
[Authorize]
public sealed class ClaimsController : ControllerBase
{
    private const int MaxUploadBytes = 12 * 1024 * 1024;
    private readonly ISender _sender;

    public ClaimsController(ISender sender) => _sender = sender;

    // ---- Requests ----

    public sealed record CreateClaimRequest(
        MarketCode Market,
        ClaimType ClaimType,
        DateTime IncidentDate,
        string Description,
        string Location,
        decimal EstimatedLoss);

    public sealed record AssignClaimRequest(Guid OfficerId);

    public sealed record RequestInformationRequest(string Question);

    public sealed record InformationResponseRequest(Guid InformationRequestId, string Response);

    public sealed record AssessmentRequest(
        string DamageDescription,
        decimal AssessedAmount,
        AssessmentRecommendation Recommendation,
        string Remarks);

    public sealed record DecisionRequest(DecisionType DecisionType, decimal? ApprovedAmount, string Remarks);

    public sealed record SettlementRequest(decimal SettlementAmount, DateTime SettlementDate, string? Remarks);

    public sealed record UploadDocumentForm(IFormFile? File);

    // ---- Submission and retrieval ----

    /// <summary>Submits a new claim for the signed-in claimant.</summary>
    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Claimant))]
    [ProducesResponseType(typeof(ClaimSummaryDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ClaimSummaryDto>> Create(CreateClaimRequest request, CancellationToken cancellationToken)
    {
        var claim = await _sender.Send(
            new CreateClaimCommand(
                request.Market,
                request.ClaimType,
                request.IncidentDate,
                request.Description,
                request.Location,
                request.EstimatedLoss),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = claim.Id }, claim);
    }

    /// <summary>Paged claim list. The server scopes rows by role and market.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ClaimSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ClaimSummaryDto>>> GetList(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] MarketCode? market = null,
        [FromQuery] ClaimType? claimType = null,
        [FromQuery] ClaimStatus? status = null,
        [FromQuery] Guid? assignedOfficerId = null,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        CancellationToken cancellationToken = default) =>
        Ok(await _sender.Send(
            new GetClaimsQuery(page, pageSize, market, claimType, status, assignedOfficerId, search, sortBy, sortDirection),
            cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ClaimDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClaimDetailDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await _sender.Send(new GetClaimByIdQuery(id), cancellationToken));

    /// <summary>Tracks a claim by claim number, subject to the caller's access scope.</summary>
    [HttpGet("track/{claimNumber}")]
    [ProducesResponseType(typeof(ClaimDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDetailDto>> Track(string claimNumber, CancellationToken cancellationToken) =>
        Ok(await _sender.Send(new TrackClaimQuery(claimNumber), cancellationToken));

    // ---- Workflow ----

    /// <summary>Assigns a claim to an officer. Officers may only pick up claims for themselves.</summary>
    [HttpPost("{id:guid}/assign")]
    [Authorize(Roles = $"{nameof(UserRole.ClaimsOfficer)},{nameof(UserRole.Manager)}")]
    [ProducesResponseType(typeof(ClaimDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDetailDto>> Assign(Guid id, AssignClaimRequest request, CancellationToken cancellationToken) =>
        Ok(await _sender.Send(new AssignClaimCommand(id, request.OfficerId), cancellationToken));

    [HttpPost("{id:guid}/request-information")]
    [Authorize(Roles = $"{nameof(UserRole.ClaimsOfficer)},{nameof(UserRole.Manager)}")]
    [ProducesResponseType(typeof(ClaimDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDetailDto>> RequestInformation(
        Guid id,
        RequestInformationRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(new RequestInformationCommand(id, request.Question), cancellationToken));

    /// <summary>Claimant answers an information request. Answering the last open request resumes review.</summary>
    [HttpPost("{id:guid}/information-responses")]
    [Authorize(Roles = nameof(UserRole.Claimant))]
    [ProducesResponseType(typeof(ClaimDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDetailDto>> RespondToInformation(
        Guid id,
        InformationResponseRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new RespondToInformationCommand(id, request.InformationRequestId, request.Response),
            cancellationToken));

    /// <summary>Records an officer assessment. The first assessment moves the claim into Assessment.</summary>
    [HttpPost("{id:guid}/assessment")]
    [Authorize(Roles = $"{nameof(UserRole.ClaimsOfficer)},{nameof(UserRole.Manager)}")]
    [ProducesResponseType(typeof(ClaimDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDetailDto>> RecordAssessment(
        Guid id,
        AssessmentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new RecordAssessmentCommand(id, request.DamageDescription, request.AssessedAmount, request.Recommendation, request.Remarks),
            cancellationToken));

    [HttpPost("{id:guid}/decision")]
    [Authorize(Roles = $"{nameof(UserRole.ClaimsOfficer)},{nameof(UserRole.Manager)}")]
    [ProducesResponseType(typeof(ClaimDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDetailDto>> RecordDecision(
        Guid id,
        DecisionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new RecordDecisionCommand(id, request.DecisionType, request.ApprovedAmount, request.Remarks),
            cancellationToken));

    [HttpPost("{id:guid}/settlement")]
    [Authorize(Roles = $"{nameof(UserRole.ClaimsOfficer)},{nameof(UserRole.Manager)}")]
    [ProducesResponseType(typeof(ClaimDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDetailDto>> Settle(
        Guid id,
        SettlementRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new SettleClaimCommand(id, request.SettlementAmount, request.SettlementDate, request.Remarks),
            cancellationToken));

    // ---- Documents ----

    [HttpPost("{id:guid}/documents")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(typeof(ClaimDocumentDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ClaimDocumentDto>> Upload(Guid id, [FromForm] UploadDocumentForm form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = "Select a file to upload."
            });
        }

        await using var stream = form.File.OpenReadStream();
        var document = await _sender.Send(
            new UploadDocumentCommand(id, form.File.FileName, form.File.ContentType, form.File.Length, stream),
            cancellationToken);

        return CreatedAtAction(nameof(GetDocuments), new { id }, document);
    }

    [HttpGet("{id:guid}/documents")]
    [ProducesResponseType(typeof(IReadOnlyList<ClaimDocumentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ClaimDocumentDto>>> GetDocuments(Guid id, CancellationToken cancellationToken) =>
        Ok(await _sender.Send(new GetClaimDocumentsQuery(id), cancellationToken));

    [HttpGet("{id:guid}/documents/{documentId:guid}/download")]
    public async Task<IActionResult> Download(Guid id, Guid documentId, CancellationToken cancellationToken)
    {
        var (fileName, contentType, content) = await _sender.Send(
            new GetClaimDocumentFileQuery(id, documentId),
            cancellationToken);

        return File(content, contentType, fileName);
    }
}

using Claims.Application.Claims.Dtos;
using Claims.Application.Common.Exceptions;
using Claims.Application.Common.Interfaces;
using Claims.Application.Common.Security;
using Claims.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Claims.Application.Claims.Commands;

public sealed record RecordAssessmentCommand(
    Guid ClaimId,
    string DamageDescription,
    decimal AssessedAmount,
    AssessmentRecommendation Recommendation,
    string Remarks) : IRequest<ClaimDetailDto>;

public sealed class RecordAssessmentCommandValidator : AbstractValidator<RecordAssessmentCommand>
{
    public RecordAssessmentCommandValidator()
    {
        RuleFor(x => x.ClaimId).NotEmpty();
        RuleFor(x => x.DamageDescription)
            .NotEmpty()
            .MinimumLength(10).WithMessage("Describe the assessed damage in at least 10 characters.")
            .MaximumLength(4000);
        RuleFor(x => x.AssessedAmount).GreaterThanOrEqualTo(0).LessThanOrEqualTo(100_000_000m);
        RuleFor(x => x.Recommendation).IsInEnum();
        RuleFor(x => x.Remarks).MaximumLength(2000);
    }
}

public sealed class RecordAssessmentCommandHandler : IRequestHandler<RecordAssessmentCommand, ClaimDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _clock;

    public RecordAssessmentCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<ClaimDetailDto> Handle(RecordAssessmentCommand request, CancellationToken cancellationToken)
    {
        var claim = await ClaimLoader.LoadForUpdateAsync(_db, request.ClaimId, cancellationToken);

        if (!ClaimAccessRules.CanManageWorkflow(claim, _currentUser))
        {
            throw new ForbiddenException("Only the assigned claims officer or a manager can assess this claim.");
        }

        claim.RecordAssessment(
            _currentUser.UserId,
            request.DamageDescription,
            request.AssessedAmount,
            request.Recommendation,
            request.Remarks,
            _clock.UtcNow);

        await _db.SaveChangesAsync(cancellationToken);

        var names = await ClaimLoader.GetNamesForClaimAsync(_db, claim, cancellationToken);
        return ClaimMapping.ToDetail(claim, names, _currentUser);
    }
}

public sealed record RecordDecisionCommand(
    Guid ClaimId,
    DecisionType DecisionType,
    decimal? ApprovedAmount,
    string Remarks) : IRequest<ClaimDetailDto>;

public sealed class RecordDecisionCommandValidator : AbstractValidator<RecordDecisionCommand>
{
    public RecordDecisionCommandValidator()
    {
        RuleFor(x => x.ClaimId).NotEmpty();
        RuleFor(x => x.DecisionType).IsInEnum();
        RuleFor(x => x.Remarks)
            .NotEmpty()
            .MinimumLength(5).WithMessage("Record the reason for the decision (at least 5 characters).")
            .MaximumLength(2000);
        RuleFor(x => x.ApprovedAmount)
            .GreaterThan(0)
            .When(x => x.DecisionType == DecisionType.Approved)
            .WithMessage("An approved decision requires an approved amount greater than zero.");
        RuleFor(x => x.ApprovedAmount)
            .LessThanOrEqualTo(100_000_000m);
    }
}

public sealed class RecordDecisionCommandHandler : IRequestHandler<RecordDecisionCommand, ClaimDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _clock;

    public RecordDecisionCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<ClaimDetailDto> Handle(RecordDecisionCommand request, CancellationToken cancellationToken)
    {
        var claim = await ClaimLoader.LoadForUpdateAsync(_db, request.ClaimId, cancellationToken);

        if (!ClaimAccessRules.CanManageWorkflow(claim, _currentUser))
        {
            throw new ForbiddenException("Only the assigned claims officer or a manager can decide this claim.");
        }

        claim.RecordDecision(_currentUser.UserId, request.DecisionType, request.ApprovedAmount, request.Remarks, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        var names = await ClaimLoader.GetNamesForClaimAsync(_db, claim, cancellationToken);
        return ClaimMapping.ToDetail(claim, names, _currentUser);
    }
}

public sealed record SettleClaimCommand(
    Guid ClaimId,
    decimal SettlementAmount,
    DateTime SettlementDate,
    string? Remarks) : IRequest<ClaimDetailDto>;

public sealed class SettleClaimCommandValidator : AbstractValidator<SettleClaimCommand>
{
    public SettleClaimCommandValidator()
    {
        RuleFor(x => x.ClaimId).NotEmpty();
        RuleFor(x => x.SettlementAmount)
            .GreaterThan(0)
            .WithMessage("The settlement amount must be greater than zero.");
        RuleFor(x => x.SettlementDate)
            .NotEmpty()
            .LessThanOrEqualTo(_ => DateTime.UtcNow.AddMinutes(5))
            .WithMessage("The settlement date cannot be in the future.");
        RuleFor(x => x.Remarks).MaximumLength(2000);
    }
}

public sealed class SettleClaimCommandHandler : IRequestHandler<SettleClaimCommand, ClaimDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _clock;

    public SettleClaimCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<ClaimDetailDto> Handle(SettleClaimCommand request, CancellationToken cancellationToken)
    {
        var claim = await ClaimLoader.LoadForUpdateAsync(_db, request.ClaimId, cancellationToken);

        if (!ClaimAccessRules.CanManageWorkflow(claim, _currentUser))
        {
            throw new ForbiddenException("Only the assigned claims officer or a manager can settle this claim.");
        }

        claim.Settle(_currentUser.UserId, request.SettlementAmount, request.SettlementDate, request.Remarks, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        var names = await ClaimLoader.GetNamesForClaimAsync(_db, claim, cancellationToken);
        return ClaimMapping.ToDetail(claim, names, _currentUser);
    }
}

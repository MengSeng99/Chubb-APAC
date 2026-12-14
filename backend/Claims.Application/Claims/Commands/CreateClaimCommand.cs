using Claims.Application.Claims.Dtos;
using Claims.Application.Common.Exceptions;
using Claims.Application.Common.Interfaces;
using Claims.Domain.Claims;
using Claims.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Claims.Application.Claims.Commands;

public sealed record CreateClaimCommand(
    MarketCode Market,
    ClaimType ClaimType,
    DateTime IncidentDate,
    string Description,
    string Location,
    decimal EstimatedLoss) : IRequest<ClaimSummaryDto>;

public sealed class CreateClaimCommandValidator : AbstractValidator<CreateClaimCommand>
{
    public CreateClaimCommandValidator()
    {
        RuleFor(x => x.Market).IsInEnum();
        RuleFor(x => x.ClaimType).IsInEnum();
        RuleFor(x => x.IncidentDate)
            .NotEmpty()
            .LessThanOrEqualTo(_ => DateTime.UtcNow.AddMinutes(5))
            .WithMessage("The incident date cannot be in the future.");
        RuleFor(x => x.Description)
            .NotEmpty()
            .MinimumLength(10).WithMessage("Describe the incident in at least 10 characters.")
            .MaximumLength(2000);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(200);
        RuleFor(x => x.EstimatedLoss)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(100_000_000m);
    }
}

public sealed class CreateClaimCommandHandler : IRequestHandler<CreateClaimCommand, ClaimSummaryDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IClaimNumberGenerator _claimNumbers;

    public CreateClaimCommandHandler(
        IApplicationDbContext db,
        ICurrentUser currentUser,
        IDateTimeProvider clock,
        IClaimNumberGenerator claimNumbers)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _claimNumbers = claimNumbers;
    }

    public async Task<ClaimSummaryDto> Handle(CreateClaimCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.Role != UserRole.Claimant)
        {
            throw new ForbiddenException("Only a claimant can submit a claim for themselves.");
        }

        if (_currentUser.Market is null || _currentUser.Market != request.Market)
        {
            throw new ForbiddenException("You can only submit claims in your own market.");
        }

        var now = _clock.UtcNow;
        var claimNumber = await _claimNumbers.NextAsync(request.Market, cancellationToken);

        var claim = Claim.Create(
            claimNumber,
            _currentUser.UserId,
            request.Market,
            request.ClaimType,
            request.IncidentDate,
            now,
            request.Description,
            request.Location,
            request.EstimatedLoss);

        _db.Claims.Add(claim);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new ConflictException($"The claim could not be created because the claim number was taken. Please try again. ({ex.InnerException?.Message ?? ex.Message})");
        }

        var names = await ClaimLoader.GetNamesForClaimAsync(_db, claim, cancellationToken);
        return ClaimMapping.ToSummary(claim, names);
    }
}

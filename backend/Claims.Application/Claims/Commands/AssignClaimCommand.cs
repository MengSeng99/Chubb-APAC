using Claims.Application.Claims.Dtos;
using Claims.Application.Common.Exceptions;
using Claims.Application.Common.Interfaces;
using Claims.Application.Common.Security;
using Claims.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Claims.Application.Claims.Commands;

public sealed record AssignClaimCommand(Guid ClaimId, Guid OfficerId) : IRequest<ClaimDetailDto>;

public sealed class AssignClaimCommandValidator : AbstractValidator<AssignClaimCommand>
{
    public AssignClaimCommandValidator()
    {
        RuleFor(x => x.ClaimId).NotEmpty();
        RuleFor(x => x.OfficerId).NotEmpty();
    }
}

public sealed class AssignClaimCommandHandler : IRequestHandler<AssignClaimCommand, ClaimDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _clock;

    public AssignClaimCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<ClaimDetailDto> Handle(AssignClaimCommand request, CancellationToken cancellationToken)
    {
        var claim = await ClaimLoader.LoadForUpdateAsync(_db, request.ClaimId, cancellationToken);

        if (!ClaimAccessRules.CanAssign(claim, _currentUser, request.OfficerId))
        {
            throw new ForbiddenException("You are not allowed to assign this claim to that officer.");
        }

        var officer = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == request.OfficerId && u.IsActive, cancellationToken)
            ?? throw new NotFoundException("The selected claims officer was not found.");

        if (officer.Role != UserRole.ClaimsOfficer)
        {
            throw new ConflictException("Claims can only be assigned to a claims officer.");
        }

        if (officer.Market != claim.Market)
        {
            throw new ConflictException("The officer must work in the market of the claim.");
        }

        claim.Assign(officer.Id, _currentUser.UserId, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        var names = await ClaimLoader.GetNamesForClaimAsync(_db, claim, cancellationToken);
        return ClaimMapping.ToDetail(claim, names, _currentUser);
    }
}

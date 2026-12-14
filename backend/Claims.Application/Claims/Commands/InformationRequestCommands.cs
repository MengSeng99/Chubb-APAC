using Claims.Application.Claims.Dtos;
using Claims.Application.Common.Exceptions;
using Claims.Application.Common.Interfaces;
using Claims.Application.Common.Security;
using FluentValidation;
using MediatR;

namespace Claims.Application.Claims.Commands;

public sealed record RequestInformationCommand(Guid ClaimId, string Question) : IRequest<ClaimDetailDto>;

public sealed class RequestInformationCommandValidator : AbstractValidator<RequestInformationCommand>
{
    public RequestInformationCommandValidator()
    {
        RuleFor(x => x.ClaimId).NotEmpty();
        RuleFor(x => x.Question)
            .NotEmpty()
            .MinimumLength(10).WithMessage("Ask a clear question of at least 10 characters.")
            .MaximumLength(1000);
    }
}

public sealed class RequestInformationCommandHandler : IRequestHandler<RequestInformationCommand, ClaimDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _clock;

    public RequestInformationCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<ClaimDetailDto> Handle(RequestInformationCommand request, CancellationToken cancellationToken)
    {
        var claim = await ClaimLoader.LoadForUpdateAsync(_db, request.ClaimId, cancellationToken);

        if (!ClaimAccessRules.CanManageWorkflow(claim, _currentUser))
        {
            throw new ForbiddenException("Only the assigned claims officer or a manager can request information.");
        }

        claim.RequestInformation(_currentUser.UserId, request.Question, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        var names = await ClaimLoader.GetNamesForClaimAsync(_db, claim, cancellationToken);
        return ClaimMapping.ToDetail(claim, names, _currentUser);
    }
}

public sealed record RespondToInformationCommand(Guid ClaimId, Guid InformationRequestId, string Response) : IRequest<ClaimDetailDto>;

public sealed class RespondToInformationCommandValidator : AbstractValidator<RespondToInformationCommand>
{
    public RespondToInformationCommandValidator()
    {
        RuleFor(x => x.ClaimId).NotEmpty();
        RuleFor(x => x.InformationRequestId).NotEmpty();
        RuleFor(x => x.Response)
            .NotEmpty()
            .MinimumLength(5).WithMessage("Provide a response of at least 5 characters.")
            .MaximumLength(4000);
    }
}

public sealed class RespondToInformationCommandHandler : IRequestHandler<RespondToInformationCommand, ClaimDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _clock;

    public RespondToInformationCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<ClaimDetailDto> Handle(RespondToInformationCommand request, CancellationToken cancellationToken)
    {
        var claim = await ClaimLoader.LoadForUpdateAsync(_db, request.ClaimId, cancellationToken);

        if (!ClaimAccessRules.CanRespondToInformation(claim, _currentUser))
        {
            throw new ForbiddenException("Only the claimant on this claim can answer information requests.");
        }

        claim.RespondToInformation(request.InformationRequestId, _currentUser.UserId, request.Response, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        var names = await ClaimLoader.GetNamesForClaimAsync(_db, claim, cancellationToken);
        return ClaimMapping.ToDetail(claim, names, _currentUser);
    }
}

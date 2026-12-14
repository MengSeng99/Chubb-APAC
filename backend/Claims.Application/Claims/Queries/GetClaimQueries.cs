using Claims.Application.Claims.Dtos;
using Claims.Application.Common.Exceptions;
using Claims.Application.Common.Interfaces;
using Claims.Application.Common.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Claims.Application.Claims.Queries;

public sealed record GetClaimByIdQuery(Guid ClaimId) : IRequest<ClaimDetailDto>;

public sealed class GetClaimByIdQueryHandler : IRequestHandler<GetClaimByIdQuery, ClaimDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetClaimByIdQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<ClaimDetailDto> Handle(GetClaimByIdQuery request, CancellationToken cancellationToken)
    {
        var claim = await _db.Claims
            .AsNoTracking()
            .WithAllDetails()
            .FirstOrDefaultAsync(c => c.Id == request.ClaimId, cancellationToken)
            ?? throw new NotFoundException($"Claim {request.ClaimId} was not found.");

        if (!ClaimAccessRules.CanView(claim, _currentUser))
        {
            throw new ForbiddenException("You do not have access to this claim.");
        }

        var names = await ClaimLoader.GetNamesForClaimAsync(_db, claim, cancellationToken);
        return ClaimMapping.ToDetail(claim, names, _currentUser);
    }
}

/// <summary>Public tracking uses the claim number plus the caller's own authorization scope.</summary>
public sealed record TrackClaimQuery(string ClaimNumber) : IRequest<ClaimDetailDto>;

public sealed class TrackClaimQueryHandler : IRequestHandler<TrackClaimQuery, ClaimDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public TrackClaimQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<ClaimDetailDto> Handle(TrackClaimQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ClaimNumber))
        {
            throw new NotFoundException("A claim number is required.");
        }

        var number = request.ClaimNumber.Trim();
        var claim = await _db.Claims
            .AsNoTracking()
            .WithAllDetails()
            .FirstOrDefaultAsync(c => c.ClaimNumber == number, cancellationToken)
            ?? throw new NotFoundException($"No claim was found for number {number}.");

        if (!ClaimAccessRules.CanView(claim, _currentUser))
        {
            throw new ForbiddenException("You do not have access to this claim.");
        }

        var names = await ClaimLoader.GetNamesForClaimAsync(_db, claim, cancellationToken);
        return ClaimMapping.ToDetail(claim, names, _currentUser);
    }
}

public sealed record GetClaimDocumentsQuery(Guid ClaimId) : IRequest<IReadOnlyList<ClaimDocumentDto>>;

public sealed class GetClaimDocumentsQueryHandler : IRequestHandler<GetClaimDocumentsQuery, IReadOnlyList<ClaimDocumentDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetClaimDocumentsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ClaimDocumentDto>> Handle(GetClaimDocumentsQuery request, CancellationToken cancellationToken)
    {
        var claim = await _db.Claims
            .AsNoTracking()
            .Include(c => c.Documents)
            .FirstOrDefaultAsync(c => c.Id == request.ClaimId, cancellationToken)
            ?? throw new NotFoundException($"Claim {request.ClaimId} was not found.");

        if (!ClaimAccessRules.CanView(claim, _currentUser))
        {
            throw new ForbiddenException("You do not have access to this claim.");
        }

        var names = await ClaimLoader.GetNamesForClaimAsync(_db, claim, cancellationToken);

        return claim.Documents
            .OrderByDescending(d => d.UploadedAtUtc)
            .Select(d => new ClaimDocumentDto(
                d.Id,
                d.FileName,
                d.ContentType,
                d.SizeBytes,
                d.UploadedById,
                names.TryGetValue(d.UploadedById, out var name) ? name : null,
                d.UploadedAtUtc))
            .ToList();
    }
}

public sealed record GetClaimDocumentFileQuery(Guid ClaimId, Guid DocumentId) : IRequest<(string FileName, string ContentType, Stream Content)>;

public sealed class GetClaimDocumentFileQueryHandler
    : IRequestHandler<GetClaimDocumentFileQuery, (string FileName, string ContentType, Stream Content)>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IFileStorage _storage;

    public GetClaimDocumentFileQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, IFileStorage storage)
    {
        _db = db;
        _currentUser = currentUser;
        _storage = storage;
    }

    public async Task<(string FileName, string ContentType, Stream Content)> Handle(
        GetClaimDocumentFileQuery request,
        CancellationToken cancellationToken)
    {
        var claim = await _db.Claims
            .AsNoTracking()
            .Include(c => c.Documents)
            .FirstOrDefaultAsync(c => c.Id == request.ClaimId, cancellationToken)
            ?? throw new NotFoundException($"Claim {request.ClaimId} was not found.");

        if (!ClaimAccessRules.CanView(claim, _currentUser))
        {
            throw new ForbiddenException("You do not have access to this claim.");
        }

        var document = claim.Documents.FirstOrDefault(d => d.Id == request.DocumentId)
            ?? throw new NotFoundException("Document not found.");

        if (!_storage.Exists(document.StoragePath))
        {
            throw new NotFoundException("The stored file is no longer available.");
        }

        return (document.FileName, document.ContentType, _storage.OpenRead(document.StoragePath));
    }
}

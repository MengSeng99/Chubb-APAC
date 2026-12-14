using Claims.Application.Claims.Dtos;
using Claims.Application.Common.Exceptions;
using Claims.Application.Common.Interfaces;
using Claims.Application.Common.Security;
using MediatR;

namespace Claims.Application.Claims.Commands;

public sealed record UploadDocumentCommand(
    Guid ClaimId,
    string FileName,
    string ContentType,
    long SizeBytes,
    Stream Content) : IRequest<ClaimDocumentDto>;

public sealed class UploadDocumentCommandHandler : IRequestHandler<UploadDocumentCommand, ClaimDocumentDto>
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;

    public static readonly string[] AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png", ".docx"];

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IFileStorage _storage;

    public UploadDocumentCommandHandler(
        IApplicationDbContext db,
        ICurrentUser currentUser,
        IDateTimeProvider clock,
        IFileStorage storage)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _storage = storage;
    }

    public async Task<ClaimDocumentDto> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        var claim = await ClaimLoader.LoadForUpdateAsync(_db, request.ClaimId, cancellationToken);

        if (!ClaimAccessRules.CanUploadDocument(claim, _currentUser))
        {
            throw new ForbiddenException("You are not allowed to upload documents to this claim.");
        }

        var originalName = Path.GetFileName(request.FileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(originalName))
        {
            throw new ValidationFailedException(new Dictionary<string, string[]>
            {
                ["file"] = ["A file is required."]
            });
        }

        var extension = Path.GetExtension(originalName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            throw new ValidationFailedException(new Dictionary<string, string[]>
            {
                ["file"] = [$"File type '{extension}' is not allowed. Allowed: {string.Join(", ", AllowedExtensions)}."]
            });
        }

        if (request.SizeBytes <= 0)
        {
            throw new ValidationFailedException(new Dictionary<string, string[]>
            {
                ["file"] = ["The file is empty."]
            });
        }

        if (request.SizeBytes > MaxFileSizeBytes)
        {
            throw new ValidationFailedException(new Dictionary<string, string[]>
            {
                ["file"] = ["The file is larger than the 10 MB limit."]
            });
        }

        var now = _clock.UtcNow;
        var storagePath = await _storage.SaveAsync(request.ClaimId, originalName, request.Content, cancellationToken);

        var document = claim.AddDocument(
            originalName,
            storagePath,
            string.IsNullOrWhiteSpace(request.ContentType) ? "application/octet-stream" : request.ContentType,
            request.SizeBytes,
            _currentUser.UserId,
            now);

        await _db.SaveChangesAsync(cancellationToken);

        return new ClaimDocumentDto(
            document.Id,
            document.FileName,
            document.ContentType,
            document.SizeBytes,
            document.UploadedById,
            _currentUser.Email,
            document.UploadedAtUtc);
    }
}

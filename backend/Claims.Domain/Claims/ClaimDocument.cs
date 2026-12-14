using Claims.Domain.Common;
using Claims.Domain.Exceptions;

namespace Claims.Domain.Claims;

public sealed class ClaimDocument : Entity
{
    private ClaimDocument()
    {
    }

    public Guid ClaimId { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string StoragePath { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public Guid UploadedById { get; private set; }
    public DateTime UploadedAtUtc { get; private set; }

    internal static ClaimDocument Create(
        Guid claimId,
        string fileName,
        string storagePath,
        string contentType,
        long sizeBytes,
        Guid uploadedById,
        DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(storagePath))
        {
            throw new DomainException("Document file name and storage path are required.");
        }

        if (sizeBytes <= 0)
        {
            throw new DomainException("The uploaded document is empty.");
        }

        return new ClaimDocument
        {
            ClaimId = claimId,
            FileName = fileName,
            StoragePath = storagePath,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            UploadedById = uploadedById,
            UploadedAtUtc = nowUtc
        };
    }
}

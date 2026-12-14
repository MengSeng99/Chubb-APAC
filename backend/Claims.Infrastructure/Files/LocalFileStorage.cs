using Claims.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Claims.Infrastructure.Files;

/// <summary>
/// Local disk storage for demonstration uploads. Files must live under the configured root
/// and get a generated name, so a crafted file name cannot escape the storage folder.
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;
    private readonly ILogger<LocalFileStorage> _logger;

    public LocalFileStorage(string rootPath, ILogger<LocalFileStorage> logger)
    {
        _rootPath = Path.GetFullPath(rootPath);
        _logger = logger;
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(Guid claimId, string fileName, Stream content, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var folder = Path.Combine(_rootPath, "claims", claimId.ToString("N"));
        Directory.CreateDirectory(folder);

        var storedName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(folder, storedName);

        await using (var target = File.Create(fullPath))
        {
            await content.CopyToAsync(target, cancellationToken);
        }

        var relative = Path.GetRelativePath(_rootPath, fullPath).Replace('\\', '/');
        _logger.LogInformation("Stored document for claim {ClaimId} at {Path}", claimId, relative);
        return relative;
    }

    public Stream OpenRead(string storagePath) => File.OpenRead(Resolve(storagePath));

    public bool Exists(string storagePath) => File.Exists(Resolve(storagePath));

    private string Resolve(string storagePath)
    {
        var full = Path.GetFullPath(Path.Combine(_rootPath, storagePath));
        if (!full.StartsWith(_rootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Resolved storage path is outside the configured storage root.");
        }

        return full;
    }
}

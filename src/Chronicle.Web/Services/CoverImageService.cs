using Microsoft.AspNetCore.Hosting;

namespace Chronicle.Web.Services;

public interface ICoverImageService
{
    /// <summary>Validates and stores an uploaded cover image, returning the web-relative path.</summary>
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);

    /// <summary>Deletes a previously stored cover image given its web-relative path, if owned by the active workspace.</summary>
    void Delete(string? webPath);
}

public class CoverImageService : ICoverImageService
{
    private const long MaxBytes = 5 * 1024 * 1024; // 5 MB
    private static readonly IReadOnlyDictionary<string, string> AllowedTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
    };

    private readonly IWebHostEnvironment _env;
    private readonly ICurrentWorkspaceAccessor _workspaceAccessor;

    public CoverImageService(IWebHostEnvironment env, ICurrentWorkspaceAccessor workspaceAccessor)
    {
        _env = env;
        _workspaceAccessor = workspaceAccessor;
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            throw new InvalidOperationException("No file was uploaded.");
        }

        if (file.Length > MaxBytes)
        {
            throw new InvalidOperationException("Cover image must be 5 MB or smaller.");
        }

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(extension) ||
            !AllowedTypes.TryGetValue(extension, out var expectedContentType) ||
            !string.Equals(file.ContentType, expectedContentType, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Cover image must be a JPG, PNG, GIF, or WEBP file.");
        }

        var workspaceId = _workspaceAccessor.WorkspaceId
            ?? throw new InvalidOperationException("No active workspace.");

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", workspaceId.ToString());
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadsDir, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        return $"/uploads/{workspaceId}/{fileName}";
    }

    public void Delete(string? webPath)
    {
        var workspaceId = _workspaceAccessor.WorkspaceId;
        if (string.IsNullOrWhiteSpace(webPath) || workspaceId is null)
        {
            return;
        }

        // Refuse to delete a path that isn't under the active workspace's own folder.
        var expectedPrefix = $"/uploads/{workspaceId}/";
        if (!webPath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(webPath);
        if (string.IsNullOrEmpty(fileName))
        {
            return;
        }

        var fullPath = Path.Combine(_env.WebRootPath, "uploads", workspaceId.Value.ToString(), fileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}

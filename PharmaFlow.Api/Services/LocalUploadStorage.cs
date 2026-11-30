using Microsoft.AspNetCore.Http;

namespace PharmaFlow.Api.Services;

public sealed class LocalUploadStorage : IUploadStorage
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf",
        ".jpg",
        ".jpeg",
        ".png",
        ".doc",
        ".docx"
    };

    private readonly string _rootPath;
    private readonly long _maxFileSizeBytes;

    public LocalUploadStorage(IConfiguration configuration, IHostEnvironment environment)
    {
        var configuredPath = configuration["Storage:RootPath"] ?? "App_Data/uploads";
        _rootPath = Path.GetFullPath(Path.Combine(environment.ContentRootPath, configuredPath));
        _maxFileSizeBytes = configuration.GetValue<long?>("Storage:MaxFileSizeBytes") ?? 10 * 1024 * 1024;
    }

    public async Task<StoredUpload> StoreAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length <= 0)
            throw new ArgumentException("The uploaded file is empty.");
        if (file.Length > _maxFileSizeBytes)
            throw new RequestEntityTooLargeException("The uploaded file exceeds the configured size limit.");

        var extension = Path.GetExtension(Path.GetFileName(file.FileName));
        if (!AllowedExtensions.Contains(extension))
            throw new ArgumentException("Only PDF, JPG, JPEG, PNG, DOC, and DOCX files are accepted.");

        var key = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        Directory.CreateDirectory(_rootPath);
        var path = GetPath(key);
        var completed = false;

        try
        {
            await using var stream = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            await file.CopyToAsync(stream, cancellationToken);
            completed = true;
        }
        finally
        {
            if (!completed && File.Exists(path))
                File.Delete(path);
        }

        return new StoredUpload(key, Path.GetFileName(file.FileName), GetContentType(extension), file.Length);
    }

    public FileStream OpenRead(string key)
        => new(GetPath(key), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous);

    public void Delete(string key)
    {
        var path = GetPath(key);
        if (File.Exists(path))
            File.Delete(path);
    }

    private string GetPath(string key)
    {
        if (string.IsNullOrWhiteSpace(key) ||
            key != Path.GetFileName(key) ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(key), "N", out _) ||
            !AllowedExtensions.Contains(Path.GetExtension(key)))
        {
            throw new ArgumentException("The stored file key is invalid.");
        }

        return Path.Combine(_rootPath, key);
    }

    private static string GetContentType(string extension)
        => extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            _ => throw new ArgumentException("The uploaded file type is not supported.")
        };
}

public sealed class RequestEntityTooLargeException(string message) : Exception(message)
{
}

public sealed class EmailDeliveryUnavailableException()
    : Exception("Password reset email delivery is not configured.")
{
}

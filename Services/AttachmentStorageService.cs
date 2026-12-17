using Microsoft.AspNetCore.Http;

namespace HelpDesk.Services;

public sealed record StoredAttachment(
    string StoredFileName,
    string Extension);

public sealed class AttachmentStorageException : Exception
{
    public AttachmentStorageException(string message)
        : base(message)
    {
    }

    public AttachmentStorageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

public sealed class AttachmentStorageService(
    IWebHostEnvironment environment,
    IConfiguration configuration,
    ILogger<AttachmentStorageService> logger)
{
    private readonly string _rootPath = ResolveRootPath(environment, configuration);

    public async Task<StoredAttachment> SaveAsync(
        IFormFile file,
        AttachmentValidationResult validation,
        CancellationToken cancellationToken = default)
    {
        try
        {
            Directory.CreateDirectory(_rootPath);
        }
        catch (IOException exception)
        {
            throw new AttachmentStorageException(
                "The attachment storage directory could not be created.",
                exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new AttachmentStorageException(
                "The attachment storage directory is not accessible.",
                exception);
        }

        var storedFileName = $"{Guid.NewGuid():N}{validation.Extension}";
        var fullPath = GetFullPath(storedFileName);

        try
        {
            await using var input = file.OpenReadStream();
            input.Position = 0;
            await using var output = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                useAsync: true);

            await input.CopyToAsync(output, cancellationToken);
            await output.FlushAsync(cancellationToken);
        }
        catch (IOException exception)
        {
            TryDelete(fullPath);
            throw new AttachmentStorageException(
                "The attachment could not be stored.",
                exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            TryDelete(fullPath);
            throw new AttachmentStorageException(
                "The attachment storage location is not accessible.",
                exception);
        }

        return new StoredAttachment(storedFileName, validation.Extension);
    }

    public async Task<FileStream> OpenReadAsync(
        string storedFileName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = GetFullPath(storedFileName);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                "The stored attachment was not found.",
                fullPath);
        }

        try
        {
            return new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                81920,
                useAsync: true);
        }
        catch (IOException exception)
        {
            throw new AttachmentStorageException(
                "The stored attachment could not be opened.",
                exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new AttachmentStorageException(
                "The stored attachment is not accessible.",
                exception);
        }
    }

    public Task DeleteAsync(
        string storedFileName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        TryDelete(GetFullPath(storedFileName));
        return Task.CompletedTask;
    }

    private string GetFullPath(string storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName) ||
            storedFileName.Contains('/') ||
            storedFileName.Contains('\\') ||
            Path.GetFileName(storedFileName) != storedFileName)
        {
            throw new AttachmentStorageException(
                "The stored attachment name is invalid.");
        }

        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, storedFileName));
        var rootPrefix = _rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootPrefix, StringComparison.Ordinal))
        {
            throw new AttachmentStorageException(
                "The stored attachment path is outside the storage directory.");
        }

        return fullPath;
    }

    private static string ResolveRootPath(
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        var configuredPath = configuration["AttachmentStorage:RootPath"];
        var rootPath = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(environment.ContentRootPath, "App_Data", "Attachments")
            : configuredPath;

        var fullPath = Path.IsPathRooted(rootPath)
            ? Path.GetFullPath(rootPath)
            : Path.GetFullPath(Path.Combine(environment.ContentRootPath, rootPath));

        var webRootPath = string.IsNullOrWhiteSpace(environment.WebRootPath)
            ? Path.Combine(environment.ContentRootPath, "wwwroot")
            : Path.GetFullPath(environment.WebRootPath);

        if (fullPath == webRootPath ||
            fullPath.StartsWith(
                webRootPath + Path.DirectorySeparatorChar,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Attachment storage must be outside the web root.");
        }

        return fullPath;
    }

    private void TryDelete(string fullPath)
    {
        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (IOException)
        {
            logger.LogWarning(
                "Could not remove partial attachment file {FilePath}.",
                fullPath);
        }
        catch (UnauthorizedAccessException)
        {
            logger.LogWarning(
                "Could not remove partial attachment file {FilePath}.",
                fullPath);
        }
    }
}

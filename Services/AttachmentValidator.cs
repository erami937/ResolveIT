using Microsoft.AspNetCore.Http;

namespace HelpDesk.Services;

public sealed record AttachmentValidationResult(
    string SafeFileName,
    string Extension,
    string ContentType,
    long FileSize);

public sealed class AttachmentValidationException(string message)
    : Exception(message);

public sealed class AttachmentValidator
{
    private const long MaxFileSize = 5 * 1024 * 1024;
    private const int MaxFiles = 5;

    private static readonly byte[] PdfSignature =
        [(byte)'%', (byte)'P', (byte)'D', (byte)'F', (byte)'-'];
    private static readonly byte[] PngSignature =
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

    public async Task<IReadOnlyList<AttachmentValidationResult>> ValidateAsync(
        IFormFileCollection files,
        CancellationToken cancellationToken = default)
    {
        if (files.Count > MaxFiles)
        {
            throw new AttachmentValidationException(
                $"A maximum of {MaxFiles} files can be uploaded at once.");
        }

        var results = new List<AttachmentValidationResult>(files.Count);
        foreach (var file in files)
        {
            results.Add(await ValidateAsync(file, cancellationToken));
        }

        return results;
    }

    public async Task<AttachmentValidationResult> ValidateAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0)
        {
            throw new AttachmentValidationException(
                "Empty files are not allowed.");
        }

        if (file.Length > MaxFileSize)
        {
            throw new AttachmentValidationException(
                "Each attachment must be 5 MB or smaller.");
        }

        var safeFileName = ValidateFileName(file.FileName);
        var extension = Path.GetExtension(safeFileName).ToLowerInvariant();
        if (extension is not (".pdf" or ".png" or ".jpg" or ".jpeg"))
        {
            throw new AttachmentValidationException(
                "Only PDF, PNG, JPG, and JPEG files are supported.");
        }

        await using var stream = file.OpenReadStream();
        stream.Position = 0;

        var header = new byte[8];
        var bytesRead = await stream.ReadAsync(
            header.AsMemory(0, header.Length),
            cancellationToken);

        var contentType = DetermineContentType(header, bytesRead);
        if (contentType is null)
        {
            throw new AttachmentValidationException(
                "The file signature does not match a supported file type.");
        }

        if (extension == ".pdf" && contentType != "application/pdf" ||
            extension is ".png" && contentType != "image/png" ||
            extension is ".jpg" or ".jpeg" && contentType != "image/jpeg")
        {
            throw new AttachmentValidationException(
                "The file extension does not match the file signature.");
        }

        return new AttachmentValidationResult(
            safeFileName,
            extension,
            contentType,
            file.Length);
    }

    private static string ValidateFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName.Length > 255 ||
            fileName.Any(char.IsControl) ||
            fileName.Contains('/') ||
            fileName.Contains('\\') ||
            fileName.Contains("..") ||
            Path.GetFileName(fileName) != fileName)
        {
            throw new AttachmentValidationException(
                "The file name is invalid.");
        }

        return fileName.Trim();
    }

    private static string? DetermineContentType(byte[] header, int bytesRead)
    {
        if (bytesRead >= PdfSignature.Length &&
            header.AsSpan(0, PdfSignature.Length).SequenceEqual(PdfSignature))
        {
            return "application/pdf";
        }

        if (bytesRead >= PngSignature.Length &&
            header.AsSpan(0, PngSignature.Length).SequenceEqual(PngSignature))
        {
            return "image/png";
        }

        if (bytesRead >= JpegSignature.Length &&
            header.AsSpan(0, JpegSignature.Length).SequenceEqual(JpegSignature))
        {
            return "image/jpeg";
        }

        return null;
    }
}

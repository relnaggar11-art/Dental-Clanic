using DentalClinic.Application.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Infrastructure.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DentalClinic.Infrastructure.Services;

public sealed class LocalSecureFileStorageService : IFileStorageService
{
    private static readonly Dictionary<string, string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".pdf"] = "application/pdf"
    };

    private readonly string _rootPath;
    private readonly long _maxFileSizeBytes;

    public LocalSecureFileStorageService(IOptions<StorageSettings> options, IHostEnvironment hostEnvironment)
    {
        var settings = options.Value;
        _maxFileSizeBytes = settings.MaxFileSizeBytes > 0 ? settings.MaxFileSizeBytes : 10 * 1024 * 1024;

        _rootPath = Path.IsPathRooted(settings.UploadsRootPath)
            ? Path.GetFullPath(settings.UploadsRootPath)
            : Path.GetFullPath(Path.Combine(hostEnvironment.ContentRootPath, settings.UploadsRootPath));

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<StoredFileResult> SaveValidatedFileAsync(
        Stream content,
        string originalFileName,
        string declaredContentType,
        long fileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        if (fileSizeBytes <= 0)
        {
            throw new BusinessRuleException("Uploaded file cannot be empty.", "empty_file");
        }

        if (fileSizeBytes > _maxFileSizeBytes)
        {
            throw new BusinessRuleException($"File size exceeds the maximum allowed limit of {_maxFileSizeBytes / (1024 * 1024)} MB.", "file_too_large");
        }

        var extension = Path.GetExtension(Path.GetFileName(originalFileName)).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension) || !AllowedContentTypes.TryGetValue(extension, out var safeContentType))
        {
            throw new BusinessRuleException("Unsupported file extension. Allowed types: .jpg, .jpeg, .png, .webp, .pdf.", "invalid_file_extension");
        }

        var header = new byte[12];
        var bytesRead = await content.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (!HasValidMagicBytes(extension, header.AsSpan(0, bytesRead)))
        {
            throw new BusinessRuleException("File content signature does not match the declared file extension.", "invalid_file_signature");
        }

        if (content.CanSeek)
        {
            content.Position = 0;
        }

        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = ResolveSafePath(storedFileName);

        await using var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        if (!content.CanSeek)
        {
            await fileStream.WriteAsync(header.AsMemory(0, bytesRead), cancellationToken);
        }
        await content.CopyToAsync(fileStream, cancellationToken);

        return new StoredFileResult(storedFileName, safeContentType, fileSizeBytes);
    }

    public Task<Stream> OpenReadAsync(string storedFileName, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(storedFileName);
        if (!File.Exists(fullPath))
        {
            throw new NotFoundException("Attachment file", storedFileName);
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult(stream);
    }

    public Task DeleteIfExistsAsync(string storedFileName, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(storedFileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string ResolveSafePath(string storedFileName)
    {
        var safeName = Path.GetFileName(storedFileName);
        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, safeName));
        if (!fullPath.StartsWith(_rootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException("Invalid file storage path.", "path_traversal_blocked");
        }

        return fullPath;
    }

    private static bool HasValidMagicBytes(string extension, ReadOnlySpan<byte> header)
    {
        return extension switch
        {
            ".png" => header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".pdf" => header.Length >= 4 && header[..4].SequenceEqual(new byte[] { 0x25, 0x50, 0x44, 0x46 }),
            ".webp" => header.Length >= 12
                && header[..4].SequenceEqual("RIFF"u8)
                && header[8..12].SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}

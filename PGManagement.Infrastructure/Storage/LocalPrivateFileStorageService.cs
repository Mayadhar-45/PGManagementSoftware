using PGManagement.Application.Common.Interfaces;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Infrastructure.Storage;

public sealed class LocalPrivateFileStorageService : IFileStorageService
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly Dictionary<string, string[]> AllowedExtensionsAndMimeTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = ["image/jpeg"],
            [".jpeg"] = ["image/jpeg"],
            [".png"] = ["image/png"],
            [".webp"] = ["image/webp"],
            [".pdf"] = ["application/pdf"]
        };

    private readonly string _canonicalRootPath;

    public LocalPrivateFileStorageService(string storageRootPath)
    {
        _canonicalRootPath = Path.GetFullPath(storageRootPath);
        Directory.CreateDirectory(_canonicalRootPath);
    }

    public async Task<StoredFileResult> SaveRegistrationDocumentAsync(
        Guid organizationId,
        Guid registrationId,
        Stream fileStream,
        string originalFileName,
        string contentType,
        long fileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        if (fileSizeBytes <= 0 || fileSizeBytes > MaxFileSizeBytes)
        {
            throw new BadRequestException("File size must be between 1 byte and 5 MB.");
        }

        var safeOriginalName = Path.GetFileName(originalFileName).Trim();
        var extension = Path.GetExtension(safeOriginalName).ToLowerInvariant();
        if (string.IsNullOrEmpty(extension) || !AllowedExtensionsAndMimeTypes.TryGetValue(extension, out var validMimeTypes))
        {
            throw new BadRequestException("Unsupported file type. Allowed formats: JPG, PNG, WEBP, PDF.");
        }

        var normalizedContentType = contentType.Trim().ToLowerInvariant();
        if (!validMimeTypes.Contains(normalizedContentType))
        {
            throw new BadRequestException("File MIME type does not match its file extension.");
        }

        await using var buffer = new MemoryStream();
        await fileStream.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length == 0 || buffer.Length > MaxFileSizeBytes)
        {
            throw new BadRequestException("Uploaded file exceeds the 5 MB size limit.");
        }

        var bytes = buffer.ToArray();
        if (!HasValidSignature(extension, bytes))
        {
            throw new BadRequestException("File contents do not match the declared file format.");
        }

        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var relativePath = Path.Combine("orgs", organizationId.ToString("N"), "registrations", registrationId.ToString("N"), storedFileName);
        var fullTargetPath = ResolveSafePath(relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(fullTargetPath)!);
        await File.WriteAllBytesAsync(fullTargetPath, bytes, cancellationToken);

        return new StoredFileResult(
            safeOriginalName,
            storedFileName,
            relativePath.Replace('\\', '/'),
            normalizedContentType,
            bytes.Length);
    }

    public Task<Stream> OpenReadAsync(string storageRelativePath, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(storageRelativePath);
        if (!File.Exists(fullPath))
        {
            throw new NotFoundException("Stored document file could not be found.");
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, useAsync: true);
        return Task.FromResult(stream);
    }

    private string ResolveSafePath(string relativePath)
    {
        var sanitized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        var combined = Path.GetFullPath(Path.Combine(_canonicalRootPath, sanitized));
        var rootWithSeparator = _canonicalRootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _canonicalRootPath
            : _canonicalRootPath + Path.DirectorySeparatorChar;

        if (!combined.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException("Invalid file storage path.");
        }

        return combined;
    }

    private static bool HasValidSignature(string extension, ReadOnlySpan<byte> data)
    {
        return extension switch
        {
            ".jpg" or ".jpeg" => data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF,
            ".png" => data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47
                      && data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A,
            ".webp" => data.Length >= 12
                       && data[0] == (byte)'R' && data[1] == (byte)'I' && data[2] == (byte)'F' && data[3] == (byte)'F'
                       && data[8] == (byte)'W' && data[9] == (byte)'E' && data[10] == (byte)'B' && data[11] == (byte)'P',
            ".pdf" => data.Length >= 5 && data[0] == (byte)'%' && data[1] == (byte)'P'
                      && data[2] == (byte)'D' && data[3] == (byte)'F' && data[4] == (byte)'-',
            _ => false
        };
    }
}

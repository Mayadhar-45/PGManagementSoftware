namespace PGManagement.Application.Common.Interfaces;

public sealed record StoredFileResult(
    string OriginalFileName,
    string StoredFileName,
    string StorageRelativePath,
    string ContentType,
    long FileSizeBytes);

public interface IFileStorageService
{
    Task<StoredFileResult> SaveRegistrationDocumentAsync(
        Guid organizationId,
        Guid registrationId,
        Stream fileStream,
        string originalFileName,
        string contentType,
        long fileSizeBytes,
        CancellationToken cancellationToken = default);

    Task<Stream> OpenReadAsync(string storageRelativePath, CancellationToken cancellationToken = default);
}

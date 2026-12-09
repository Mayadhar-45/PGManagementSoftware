namespace PGManagement.Application.Services;

public sealed record DocumentDownloadResult(
    Stream FileStream,
    string ContentType,
    string OriginalFileName);

public interface IDocumentService
{
    Task<DocumentDownloadResult> DownloadAsync(Guid documentId, CancellationToken cancellationToken = default);
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGManagement.Application.Services;

namespace PGManagement.App.Server.Controllers;

[ApiController]
[Authorize(Policy = "RequireOwner")]
[Route("api/v1/[controller]")]
public sealed class DocumentsController(IDocumentService documentService) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var result = await documentService.DownloadAsync(id, cancellationToken);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(result.FileStream, result.ContentType, result.OriginalFileName);
    }
}

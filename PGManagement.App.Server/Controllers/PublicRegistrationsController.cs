using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PGManagement.Application.DTOs.Registrations;
using PGManagement.Application.DTOs.Tenants;
using PGManagement.Application.Services;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.App.Server.Controllers;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting("public-registration")]
[Route("api/v1/public/registrations")]
public sealed class PublicRegistrationsController(ITenantRegistrationService registrationService) : ControllerBase
{
    [HttpGet("{token}")]
    [ProducesResponseType<PublicRegistrationContextDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PublicRegistrationContextDto>> GetContext(
        string token,
        CancellationToken cancellationToken)
    {
        return Ok(await registrationService.GetPublicContextAsync(token, cancellationToken));
    }

    [HttpPost("{token}/documents")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType<TenantDocumentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TenantDocumentDto>> UploadDocument(
        string token,
        [FromForm] DocumentType documentType,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new BadRequestException("Please select a file to upload.");
        }

        await using var stream = file.OpenReadStream();
        var uploaded = await registrationService.UploadPublicDocumentAsync(
            token,
            documentType,
            stream,
            file.FileName,
            file.ContentType,
            file.Length,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, uploaded);
    }

    [HttpPost("{token}/submit")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit(
        string token,
        [FromBody] SubmitPublicRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        await registrationService.SubmitPublicAsync(token, request, cancellationToken);
        return NoContent();
    }
}

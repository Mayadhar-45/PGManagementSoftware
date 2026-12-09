using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGManagement.Application.DTOs.Subscriptions;
using PGManagement.Application.Services;

namespace PGManagement.App.Server.Controllers;

[ApiController]
[Authorize(Policy = "RequireOwner")]
[Route("api/v1/[controller]")]
public sealed class NotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<OwnerNotificationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OwnerNotificationDto>>> GetMine(CancellationToken cancellationToken)
    {
        return Ok(await notificationService.GetMyNotificationsAsync(cancellationToken));
    }

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await notificationService.MarkReadAsync(id, cancellationToken);
        return NoContent();
    }
}

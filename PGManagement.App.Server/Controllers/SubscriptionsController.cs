using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGManagement.Application.DTOs.Subscriptions;
using PGManagement.Application.Services;

namespace PGManagement.App.Server.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class SubscriptionsController(ISubscriptionService subscriptionService) : ControllerBase
{
    [HttpGet("plans")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<SubscriptionPlanDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SubscriptionPlanDto>>> GetPlans(CancellationToken cancellationToken)
    {
        return Ok(await subscriptionService.GetAvailablePlansAsync(cancellationToken));
    }

    [HttpGet("current")]
    [Authorize(Policy = "RequireOwner")]
    [ProducesResponseType<CurrentSubscriptionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrentSubscriptionDto>> GetCurrent(CancellationToken cancellationToken)
    {
        return Ok(await subscriptionService.GetCurrentAsync(cancellationToken));
    }

    [HttpGet("transactions")]
    [Authorize(Policy = "RequireOwner")]
    [ProducesResponseType<IReadOnlyList<SubscriptionTransactionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SubscriptionTransactionDto>>> GetTransactions(
        CancellationToken cancellationToken)
    {
        return Ok(await subscriptionService.GetTransactionsAsync(cancellationToken));
    }

    [HttpPost("request-upgrade")]
    [Authorize(Policy = "RequireOwner")]
    [ProducesResponseType<SubscriptionTransactionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SubscriptionTransactionDto>> RequestUpgrade(
        [FromBody] ChangePlanRequest request,
        CancellationToken cancellationToken)
    {
        var tx = await subscriptionService.RequestUpgradeAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, tx);
    }

    [HttpPost("request-renewal")]
    [Authorize(Policy = "RequireOwner")]
    [ProducesResponseType<SubscriptionTransactionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SubscriptionTransactionDto>> RequestRenewal(
        [FromBody] RenewSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        var tx = await subscriptionService.RequestRenewalAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, tx);
    }
}

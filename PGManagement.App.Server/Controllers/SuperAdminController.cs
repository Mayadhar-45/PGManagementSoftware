using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGManagement.Application.DTOs.Subscriptions;
using PGManagement.Application.DTOs.SuperAdmin;
using PGManagement.Application.Services;
using PGManagement.Domain.Enums;

namespace PGManagement.App.Server.Controllers;

[ApiController]
[Authorize(Policy = "RequireSuperAdmin")]
[Route("api/v1/superadmin")]
public sealed class SuperAdminController(ISuperAdminService superAdminService) : ControllerBase
{
    [HttpGet("overview")]
    [ProducesResponseType<SuperAdminOverviewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SuperAdminOverviewDto>> GetOverview(CancellationToken cancellationToken)
    {
        return Ok(await superAdminService.GetOverviewAsync(cancellationToken));
    }

    [HttpGet("owners")]
    [ProducesResponseType<IReadOnlyList<SuperAdminOwnerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SuperAdminOwnerDto>>> GetOwners(CancellationToken cancellationToken)
    {
        return Ok(await superAdminService.GetOwnersAsync(cancellationToken));
    }

    [HttpGet("properties")]
    [ProducesResponseType<IReadOnlyList<SuperAdminPropertyDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SuperAdminPropertyDto>>> GetProperties(
        CancellationToken cancellationToken)
    {
        return Ok(await superAdminService.GetPropertiesAsync(cancellationToken));
    }

    [HttpGet("subscriptions")]
    [ProducesResponseType<IReadOnlyList<SuperAdminSubscriptionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SuperAdminSubscriptionDto>>> GetSubscriptions(
        [FromQuery] SubscriptionStatus? status,
        CancellationToken cancellationToken)
    {
        return Ok(await superAdminService.GetSubscriptionsAsync(status, cancellationToken));
    }

    [HttpPost("subscriptions/{organizationId:guid}/activate")]
    [ProducesResponseType<SuperAdminSubscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SuperAdminSubscriptionDto>> ActivateSubscription(
        Guid organizationId,
        [FromBody] ActivateSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await superAdminService.ActivateSubscriptionAsync(organizationId, request, cancellationToken));
    }

    [HttpPost("subscriptions/{organizationId:guid}/extend-trial")]
    [ProducesResponseType<SuperAdminSubscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SuperAdminSubscriptionDto>> ExtendTrial(
        Guid organizationId,
        [FromBody] ExtendSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await superAdminService.ExtendSubscriptionAsync(organizationId, request, cancellationToken));
    }

    [HttpPut("subscriptions/{organizationId:guid}/status")]
    [ProducesResponseType<SuperAdminSubscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SuperAdminSubscriptionDto>> UpdateSubscriptionStatus(
        Guid organizationId,
        [FromBody] UpdateSubscriptionStatusRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await superAdminService.UpdateSubscriptionStatusAsync(organizationId, request, cancellationToken));
    }

    [HttpGet("plans")]
    [ProducesResponseType<IReadOnlyList<SubscriptionPlanDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SubscriptionPlanDto>>> GetAllPlans(CancellationToken cancellationToken)
    {
        return Ok(await superAdminService.GetAllPlansAsync(cancellationToken));
    }

    [HttpPut("plans/{planId:guid}")]
    [ProducesResponseType<SubscriptionPlanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubscriptionPlanDto>> UpdatePlan(
        Guid planId,
        [FromBody] UpdateSubscriptionPlanRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await superAdminService.UpdatePlanAsync(planId, request, cancellationToken));
    }

    [HttpGet("settings/trial")]
    [ProducesResponseType<object>(StatusCodes.Status200OK)]
    public async Task<ActionResult<object>> GetDefaultTrialDays(CancellationToken cancellationToken)
    {
        var days = await superAdminService.GetDefaultTrialDaysAsync(cancellationToken);
        return Ok(new { defaultTrialDays = days });
    }

    [HttpPut("settings/trial")]
    [ProducesResponseType<object>(StatusCodes.Status200OK)]
    public async Task<ActionResult<object>> UpdateDefaultTrialDays(
        [FromBody] UpdateTrialSettingRequest request,
        CancellationToken cancellationToken)
    {
        await superAdminService.UpdateDefaultTrialDaysAsync(request, cancellationToken);
        return Ok(new { defaultTrialDays = request.DefaultTrialDays });
    }

    [HttpGet("transactions")]
    [ProducesResponseType<IReadOnlyList<SuperAdminTransactionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SuperAdminTransactionDto>>> GetTransactions(
        CancellationToken cancellationToken)
    {
        return Ok(await superAdminService.GetTransactionsAsync(cancellationToken));
    }
}

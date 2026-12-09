using Microsoft.EntityFrameworkCore;
using PGManagement.Application.Common.Extensions;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Application.DTOs.Expenses;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;
using PGManagement.Domain.Exceptions;

namespace PGManagement.Application.Services;

public sealed class ExpenseService(
    IApplicationDbContext dbContext,
    ICurrentTenantService currentTenantService,
    IFeatureEntitlementService entitlementService,
    IAuditLogService auditLogService) : IExpenseService
{
    public async Task<IReadOnlyList<ExpenseDto>> GetAllAsync(
        Guid? propertyId = null,
        ExpenseCategory? category = null,
        int? year = null,
        int? month = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Expenses
            .AsNoTracking()
            .Include(e => e.Property)
            .AsQueryable();

        if (propertyId.HasValue)
        {
            query = query.Where(e => e.PropertyId == propertyId.Value);
        }

        if (category.HasValue)
        {
            query = query.Where(e => e.Category == category.Value);
        }

        if (year.HasValue)
        {
            query = query.Where(e => e.ExpenseDate.Year == year.Value);
        }

        if (month.HasValue)
        {
            query = query.Where(e => e.ExpenseDate.Month == month.Value);
        }

        return await query
            .OrderByDescending(e => e.ExpenseDate)
            .ThenByDescending(e => e.CreatedAtUtc)
            .Select(e => new ExpenseDto(
                e.Id,
                e.PropertyId,
                e.Property.Name,
                e.Category.ToString(),
                e.Amount,
                e.ExpenseDate,
                e.Description,
                e.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<ExpenseDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Expenses
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new ExpenseDto(
                e.Id,
                e.PropertyId,
                e.Property.Name,
                e.Category.ToString(),
                e.Amount,
                e.ExpenseDate,
                e.Description,
                e.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Expense not found.");
    }

    public async Task<ExpenseDto> CreateAsync(CreateExpenseRequest request, CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var propertyExists = await dbContext.Properties
            .AnyAsync(p => p.Id == request.PropertyId, cancellationToken);

        if (!propertyExists)
        {
            throw new NotFoundException("Property not found.");
        }

        var expense = new Expense
        {
            OrganizationId = orgId,
            PropertyId = request.PropertyId,
            Category = request.Category,
            Amount = request.Amount,
            ExpenseDate = request.ExpenseDate,
            Description = request.Description.Trim(),
            RecordedByUserId = userId
        };

        dbContext.Expenses.Add(expense);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "ExpenseRecorded",
            nameof(Expense),
            expense.Id,
            new { Category = expense.Category.ToString(), expense.Amount, expense.ExpenseDate },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(expense.Id, cancellationToken);
    }

    public async Task<ExpenseDto> UpdateAsync(Guid id, UpdateExpenseRequest request, CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var expense = await dbContext.Expenses
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("Expense not found.");

        if (expense.PropertyId != request.PropertyId)
        {
            var propertyExists = await dbContext.Properties
                .AnyAsync(p => p.Id == request.PropertyId, cancellationToken);

            if (!propertyExists)
            {
                throw new NotFoundException("Property not found.");
            }
        }

        expense.PropertyId = request.PropertyId;
        expense.Category = request.Category;
        expense.Amount = request.Amount;
        expense.ExpenseDate = request.ExpenseDate;
        expense.Description = request.Description.Trim();

        await auditLogService.LogAsync(
            orgId,
            userId,
            "ExpenseUpdated",
            nameof(Expense),
            expense.Id,
            new { Category = expense.Category.ToString(), expense.Amount },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(expense.Id, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await entitlementService.EnsureWritableSubscriptionAsync(cancellationToken);
        var orgId = currentTenantService.RequireOrganizationId();
        var userId = currentTenantService.RequireUserId();

        var expense = await dbContext.Expenses
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("Expense not found.");

        dbContext.Expenses.Remove(expense);

        await auditLogService.LogAsync(
            orgId,
            userId,
            "ExpenseDeleted",
            nameof(Expense),
            expense.Id,
            new { expense.Amount, expense.ExpenseDate },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

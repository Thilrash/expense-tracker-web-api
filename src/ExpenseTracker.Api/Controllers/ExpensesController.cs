using ExpenseTracker.Api.Contracts;
using ExpenseTracker.Core.Abstractions;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Data;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/expenses")]
public class ExpensesController(AppDbContext db, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ExpenseResponse>>> List(
        [FromQuery] ExpenseQuery query, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var expenses = db.Expenses.AsNoTracking().Where(e => e.UserId == userId);

        if (query.From is { } from) expenses = expenses.Where(e => e.Date >= from);
        if (query.To is { } to) expenses = expenses.Where(e => e.Date <= to);
        if (query.CategoryId is { } categoryId) expenses = expenses.Where(e => e.CategoryId == categoryId);

        var totalCount = await expenses.CountAsync(ct);

        var items = await expenses
            .OrderByDescending(e => e.Date).ThenByDescending(e => e.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(e => new ExpenseResponse(
                e.Id, e.Amount, e.Date, e.Description, e.CategoryId, e.Category!.Name, e.CreatedAt))
            .ToListAsync(ct);

        return new PagedResponse<ExpenseResponse>(items, query.Page, query.PageSize, totalCount);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ExpenseResponse>> Get(Guid id, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var expense = await db.Expenses.AsNoTracking()
            .Where(e => e.Id == id && e.UserId == userId)
            .Select(e => new ExpenseResponse(
                e.Id, e.Amount, e.Date, e.Description, e.CategoryId, e.Category!.Name, e.CreatedAt))
            .FirstOrDefaultAsync(ct);

        if (expense is null) return NotFound();
        return expense;
    }

    [HttpPost]
    public async Task<ActionResult<ExpenseResponse>> Create(ExpenseRequest request, CancellationToken ct)
    {
        var userId = currentUser.UserId;

        var category = await db.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.UserId == userId, ct);
        if (category is null) return CategoryNotFound();

        var expense = new Expense
        {
            Amount = request.Amount,
            Date = request.Date,
            Description = request.Description?.Trim(),
            CategoryId = category.Id,
            UserId = userId
        };

        db.Expenses.Add(expense);
        await db.SaveChangesAsync(ct);

        var response = new ExpenseResponse(
            expense.Id, expense.Amount, expense.Date, expense.Description,
            category.Id, category.Name, expense.CreatedAt);

        return CreatedAtAction(nameof(Get), new { id = expense.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, ExpenseRequest request, CancellationToken ct)
    {
        var userId = currentUser.UserId;

        var expense = await db.Expenses.FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId, ct);
        if (expense is null) return NotFound();

        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId && c.UserId == userId, ct))
            return CategoryNotFound();

        expense.Amount = request.Amount;
        expense.Date = request.Date;
        expense.Description = request.Description?.Trim();
        expense.CategoryId = request.CategoryId;

        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var deleted = await db.Expenses
            .Where(e => e.Id == id && e.UserId == userId)
            .ExecuteDeleteAsync(ct);

        if (deleted == 0) return NotFound();
        return NoContent();
    }

    private ActionResult CategoryNotFound()
    {
        ModelState.AddModelError("categoryId", "Category not found.");
        return ValidationProblem(ModelState);
    }
}
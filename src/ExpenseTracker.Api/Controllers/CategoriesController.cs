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
[Route("api/categories")]
public class CategoriesController(AppDbContext db, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CategoryResponse>>> List(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        return await db.Categories.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name))
            .ToListAsync(ct);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryResponse>> Get(Guid id, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var category = await db.Categories.AsNoTracking()
            .Where(c => c.Id == id && c.UserId == userId)
            .Select(c => new CategoryResponse(c.Id, c.Name))
            .FirstOrDefaultAsync(ct);

        if (category is null) return NotFound();
        return category;
    }

    [HttpPost]
    public async Task<ActionResult<CategoryResponse>> Create(CategoryRequest request, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var name = request.Name.Trim();

        if (await db.Categories.AnyAsync(c => c.UserId == userId && c.Name == name, ct))
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "A category with that name already exists.");

        var category = new Category { Name = name, UserId = userId };
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = category.Id }, new CategoryResponse(category.Id, category.Name));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, CategoryRequest request, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var name = request.Name.Trim();

        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);
        if (category is null) return NotFound();

        if (await db.Categories.AnyAsync(c => c.UserId == userId && c.Name == name && c.Id != id, ct))
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "A category with that name already exists.");

        category.Name = name;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var userId = currentUser.UserId;

        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);
        if (category is null) return NotFound();

        if (await db.Expenses.AnyAsync(e => e.CategoryId == id && e.UserId == userId, ct))
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "This category still has expenses.");

        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
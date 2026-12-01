using ExpenseTracker.Api.Contracts;
using ExpenseTracker.Core.Abstractions;
using ExpenseTracker.Data;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/reports")]
public class ReportsController(AppDbContext dbContext, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("monthly")]
    public async Task<ActionResult<MonthlyReportResponse>> Monthly([FromQuery] MonthlyReportQuery query,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var start = new DateOnly(query.Year, query.Month, 1);
        var end = start.AddMonths(1);

        var categories = await dbContext.Expenses.AsNoTracking()
            .Where(e => e.UserId == userId && e.Date >= start && e.Date < end)
            .GroupBy(e => new { e.CategoryId, e.Category!.Name })
            .OrderByDescending(g => g.Sum(e => e.Amount))
            .Select(g => new CategoryTotal(g.Key.CategoryId, g.Key.Name, g.Sum(e => e.Amount), g.Count()))
            .ToListAsync(cancellationToken);

        return new MonthlyReportResponse(query.Year, query.Month, categories.Sum(c => c.Total), categories.Sum(c => c.Count), categories);
    }
}
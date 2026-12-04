using Memo.Domain.Entities;
using Memo.Domain.IRepositories;
using Memo.Infra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Memo.Infra.Repositories;

internal sealed class SalesGoalRepository(AppDbContext context) : ISalesGoalRepository
{
    public Task<SalesGoal?> GetByYearAsync(int year, CancellationToken ct) =>
        context.SalesGoals.FirstOrDefaultAsync(goal => goal.Year == year, ct);

    public SalesGoal Add(SalesGoal goal)
    {
        context.SalesGoals.Add(goal);
        return goal;
    }

    public SalesGoal Delete(SalesGoal goal)
    {
        context.SalesGoals.Remove(goal);
        return goal;
    }
}

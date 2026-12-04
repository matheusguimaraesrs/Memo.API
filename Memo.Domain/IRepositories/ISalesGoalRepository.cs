using Memo.Domain.Entities;

namespace Memo.Domain.IRepositories;

public interface ISalesGoalRepository
{
    Task<SalesGoal?> GetByYearAsync(int year, CancellationToken ct);
    SalesGoal Add(SalesGoal goal);
    SalesGoal Delete(SalesGoal goal);
}

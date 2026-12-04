using Memo.Application.Common.CQRS;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.IRepositories;

namespace Memo.Application.Features.Dashboard.Commands.SaveSalesGoals;

internal sealed class SaveSalesGoalsCommandHandler(
    ISalesGoalRepository repository,
    IUnitOfWork unitOfWork) : IRequestHandler<SaveSalesGoalsCommand, int>
{
    public async Task<int> HandleAsync(SaveSalesGoalsCommand request, CancellationToken ct)
    {
        SalesGoal? goal = await repository.GetByYearAsync(request.Year, ct);

        if (request.MonthlyAmount is not > 0)
        {
            if (goal is not null)
                repository.Delete(goal);
        }
        else if (goal is null)
            repository.Add(new SalesGoal(request.Year, request.MonthlyAmount.Value));
        else if (goal.MonthlyAmount != request.MonthlyAmount.Value)
            goal.ChangeAmount(request.MonthlyAmount.Value);

        await unitOfWork.SaveChangesAsync(ct);
        return request.Year;
    }
}

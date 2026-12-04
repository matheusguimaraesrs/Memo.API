using FluentAssertions;
using Memo.Application.Features.Dashboard.Commands.SaveSalesGoals;
using Memo.Application.Features.Dashboard.Queries.GetSalesGoals;
using Memo.Application.Features.Dashboard.Responses;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;
using Xunit;

namespace Memo.Application.Tests.Features.Dashboard;

public sealed class SalesGoalsTests
{
    [Fact]
    public async Task Query_YearGoalIsTwelveTimesTheMonthlyGoal()
    {
        DateOnly today = BusinessCalendar.Today;
        ISalesGoalRepository goals = Substitute.For<ISalesGoalRepository>();
        goals.GetByYearAsync(today.Year, Arg.Any<CancellationToken>()).Returns(new SalesGoal(today.Year, 100m));
        ISaleRepository sales = Substitute.For<ISaleRepository>();
        sales.GetInvoicedWithInstallmentsAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<Sale>());

        SalesGoalsResponse result = await new GetSalesGoalsQueryHandler(goals, sales)
            .HandleAsync(new GetSalesGoalsQuery(), CancellationToken.None);

        result.MonthGoal.Should().Be(100m);
        result.YearGoal.Should().Be(1200m);
    }

    [Fact]
    public async Task Query_AchievedIsTheCommissionOfPaidInstallments()
    {
        DateOnly today = BusinessCalendar.Today;
        Sale sale = new(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.AddDays(-1), TypeSale.SALE,
            [TestSaleItem.Create(200m)], 10m);
        sale.ConfigurePaymentTerms(1, null, 0, today);
        sale.RegisterInvoice("NF", today);
        sale.Installments.Single().MarkAsPaid(DateTimeOffset.UtcNow);
        ISaleRepository sales = Substitute.For<ISaleRepository>();
        sales.GetInvoicedWithInstallmentsAsync(Arg.Any<CancellationToken>()).Returns(new[] { sale });

        SalesGoalsResponse result = await new GetSalesGoalsQueryHandler(Substitute.For<ISalesGoalRepository>(), sales)
            .HandleAsync(new GetSalesGoalsQuery(), CancellationToken.None);

        result.MonthAchieved.Should().Be(20m);
        result.YearAchieved.Should().Be(20m);
    }

    [Fact]
    public async Task Save_UpdatesTheExistingGoal()
    {
        SalesGoal goal = new(2026, 10m);
        ISalesGoalRepository repository = Substitute.For<ISalesGoalRepository>();
        repository.GetByYearAsync(2026, Arg.Any<CancellationToken>()).Returns(goal);

        await new SaveSalesGoalsCommandHandler(repository, Substitute.For<IUnitOfWork>())
            .HandleAsync(new SaveSalesGoalsCommand(2026, 15m), CancellationToken.None);

        goal.MonthlyAmount.Should().Be(15m);
        repository.DidNotReceive().Add(Arg.Any<SalesGoal>());
    }
}

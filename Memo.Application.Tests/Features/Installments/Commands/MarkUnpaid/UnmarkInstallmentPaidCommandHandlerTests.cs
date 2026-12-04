using Memo.Application.Tests;
using FluentAssertions;
using Memo.Application.Features.Installments.Commands.MarkUnpaid;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;

namespace Memo.Application.Tests.Features.Installments.Commands.MarkUnpaid;

public sealed class UnmarkInstallmentPaidCommandHandlerTests
{
    private readonly IInstallmentRepository _repository = Substitute.For<IInstallmentRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task HandleAsync_PaidInstallment_MarksItUnpaidAndSaves()
    {
        var sale = new Sale(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [TestSaleItem.Create(25m, 1)],
            10m);
        sale.ConfigurePaymentTerms(
            1,
            null,
            0,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));
        sale.RegisterInvoice("NF-123", new DateOnly(2020, 12, 10));
        Installment installment = sale.Installments.Single();
        installment.MarkAsPaid(DateTimeOffset.UtcNow);
        _repository.GetByIdAsync(installment.Id, Arg.Any<CancellationToken>()).Returns(installment);

        var handler = new UnmarkInstallmentPaidCommandHandler(_repository, _unitOfWork);
        var command = new UnmarkInstallmentPaidCommand(installment.Id);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsPaid.Should().BeFalse();
        result.PaidAt.Should().BeNull();
        installment.IsPaid.Should().BeFalse();
        _repository.Received(1).Update(installment);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}

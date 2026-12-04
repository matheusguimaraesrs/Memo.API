using Memo.Application.Tests;
using FluentAssertions;
using Memo.Application.Features.Invoices.Commands.Register;
using Memo.Domain.Common;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.IRepositories;
using NSubstitute;

namespace Memo.Application.Tests.Features.Invoices.Commands.Register;

public sealed class RegisterInvoiceCommandHandlerTests
{
    private readonly ISaleRepository _saleRepository = Substitute.For<ISaleRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task HandleAsync_RegistersInvoiceAndCreatesReceivablesFromBillingDate()
    {
        var sale = new Sale(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow,
            TypeSale.SALE,
            [TestSaleItem.Create(10m, 1)],
            10m);
        DateOnly firstDueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        sale.ConfigurePaymentTerms(3, firstDueDate, 7);
        _saleRepository.GetByIdAsync(sale.Id, Arg.Any<CancellationToken>()).Returns(sale);
        _saleRepository.Update(Arg.Any<Sale>()).Returns(call => call.Arg<Sale>());

        var handler = new RegisterInvoiceCommandHandler(_saleRepository, _unitOfWork);
        var command = new RegisterInvoiceCommand(
            sale.Id,
            "NF-2026/0001",
            new DateOnly(2020, 12, 1));

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.InvoiceNumber.Should().Be("NF-2026/0001");
        result.SaleId.Should().Be(sale.Id);
        sale.Installments.Select(installment => installment.DueDate)
            .Should().Equal(
                firstDueDate,
                firstDueDate.AddDays(7),
                firstDueDate.AddDays(14));
        sale.Installments.Sum(installment => installment.InstallmentValue).Should().Be(sale.Amount);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}

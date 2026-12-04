using Memo.Domain.Common;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

public sealed class Invoice : AuditableEntity
{
    public Guid SaleId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public DateOnly BillingDate { get; private set; }

    private Invoice() { }

    internal Invoice(Guid saleId, string invoiceNumber, DateOnly billingDate)
    {
        if (saleId == Guid.Empty)
            throw new DomainException("O pedido é obrigatório.");
        if (string.IsNullOrWhiteSpace(invoiceNumber) || invoiceNumber.Trim().Length > 100)
            throw new DomainException("O número da nota fiscal deve ter entre 1 e 100 caracteres.");
        if (billingDate == default)
            throw new DomainException("A data de faturamento é obrigatória.");

        SaleId = saleId;
        InvoiceNumber = invoiceNumber.Trim();
        BillingDate = billingDate;
    }
}

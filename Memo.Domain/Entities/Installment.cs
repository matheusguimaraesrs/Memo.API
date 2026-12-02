using Memo.Domain.Common;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

public sealed class Installment : AuditableEntity
{
    public Guid SaleId { get; private set; }
    public int InstallmentNumber { get; private set; }
    public DateOnly DueDate { get; private set; }
    public decimal InstallmentValue { get; private set; }
    public DateTimeOffset? PaidAt { get; private set; }
    public bool IsPaid => PaidAt.HasValue;

    private Installment() { }

    internal Installment(int installmentNumber, DateOnly dueDate, decimal installmentValue)
    {
        if (installmentNumber <= 0)
            throw new DomainException("O número da parcela deve ser maior que zero.");
        if (dueDate == default)
            throw new DomainException("A data de vencimento é obrigatória.");
        if (installmentValue <= 0)
            throw new DomainException("O valor da parcela deve ser maior que zero.");

        InstallmentNumber = installmentNumber;
        DueDate = dueDate;
        InstallmentValue = installmentValue;
    }

    internal void AssignToSale(Guid saleId)
    {
        if (saleId == Guid.Empty)
            throw new DomainException("A venda é obrigatória.");
        if (SaleId != Guid.Empty && SaleId != saleId)
            throw new DomainException("A parcela já pertence a outra venda.");

        SaleId = saleId;
    }

    public void MarkAsPaid(DateTimeOffset paidAt)
    {
        if (paidAt == default || paidAt > DateTimeOffset.UtcNow)
            throw new DomainException("A data de pagamento é inválida.");
        if (IsPaid)
            throw new DomainException("A parcela já foi paga.");

        PaidAt = paidAt.ToUniversalTime();
    }

    public void MarkAsUnpaid()
    {
        if (!IsPaid)
            throw new DomainException("A parcela não está marcada como paga.");

        PaidAt = null;
    }
}

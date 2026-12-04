using Memo.Domain.Common;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

/// <summary>Meta mensal de recebimento de um ano. A meta anual são doze meses dela.</summary>
public sealed class SalesGoal : AuditableEntity
{
    public int Year { get; private set; }
    public decimal MonthlyAmount { get; private set; }
    public decimal YearlyAmount => MonthlyAmount * 12;

    private SalesGoal() { }

    public SalesGoal(int year, decimal monthlyAmount)
    {
        if (year is < 2000 or > 2100)
            throw new DomainException("O ano da meta é inválido.");

        Year = year;
        ChangeAmount(monthlyAmount);
    }

    public void ChangeAmount(decimal monthlyAmount)
    {
        if (monthlyAmount <= 0)
            throw new DomainException("O valor da meta deve ser maior que zero.");

        MonthlyAmount = decimal.Round(monthlyAmount, 2);
    }
}

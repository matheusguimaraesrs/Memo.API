using Memo.Domain.Common;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

public sealed class Product : AuditableEntity
{
    public Guid CompanyId { get; private set; }
    public string Code { get; private set; } = null!;
    public string Line { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    /// <summary>Peso de uma unidade vendida (saco, fardo ou caixa), em kg.</summary>
    public decimal WeightKg { get; private set; }

    private Product() { }

    public Product(string code, string line, string name, string? description, decimal weightKg, Guid companyId)
    {
        Update(code, line, name, description, weightKg, companyId);
    }

    public void Update(string code, string line, string name, string? description, decimal weightKg, Guid companyId)
    {
        Validate(code, line, name, description, weightKg, companyId);
        CompanyId = companyId;
        Code = code.Trim();
        Line = line.Trim();
        Name = name.Trim();
        Description = description;
        WeightKg = weightKg;
    }

    private static void Validate(
        string code,
        string line,
        string name,
        string? description,
        decimal weightKg,
        Guid companyId)
    {
        if (companyId == Guid.Empty)
            throw new DomainException("A empresa é obrigatória.");
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 20)
            throw new DomainException("O código do produto é obrigatório e deve ter no máximo 20 caracteres.");
        if (string.IsNullOrWhiteSpace(line) || line.Trim().Length > 50)
            throw new DomainException("A linha do produto é obrigatória e deve ter no máximo 50 caracteres.");
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
            throw new DomainException("O nome do produto é obrigatório e deve ter no máximo 150 caracteres.");
        if (description is not null && description.Length > 255)
            throw new DomainException("A descrição não pode exceder 255 caracteres.");
        if (weightKg <= 0 || weightKg > 100_000m || decimal.Round(weightKg, 3) != weightKg)
            throw new DomainException("O peso deve ser maior que zero, com no máximo 3 casas decimais.");
    }
}

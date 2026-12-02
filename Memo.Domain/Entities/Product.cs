using Memo.Domain.Common;
using Memo.Domain.Exceptions;

namespace Memo.Domain.Entities;

public sealed class Product : AuditableEntity
{
    public Guid CompanyId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public decimal UnitPrice { get; private set; }

    private Product() { }

    public Product(string name, string? description, decimal unitPrice, Guid companyId)
    {
        Validate(name, description, unitPrice, companyId);
        CompanyId = companyId;
        Name = name;
        Description = description;
        UnitPrice = unitPrice;
    }

    public void Update(string name, string? description, decimal unitPrice, Guid companyId)
    {
        Validate(name, description, unitPrice, companyId);
        CompanyId = companyId;
        Name = name;
        Description = description;
        UnitPrice = unitPrice;
    }

    private static void Validate(string name, string? description, decimal unitPrice, Guid companyId)
    {
        if (companyId == Guid.Empty)
            throw new DomainException("A empresa é obrigatória.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do produto não pode ser nulo ou vazio.");
        if (description is not null && description.Length > 255)
            throw new DomainException("A descrição não pode exceder 255 caracteres.");
        if (unitPrice <= 0)
            throw new DomainException("O preço deve ser maior que zero.");
    }
}
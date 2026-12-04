using Memo.Domain.Common;
using Memo.Domain.Exceptions;
using Memo.Domain.ValueObjects;

namespace Memo.Domain.Entities;

public sealed class Customer : AuditableEntity
{
    public string Name { get; private set; } = null!;
    // Nulos apenas em clientes cadastrados antes da inclusão desses campos.
    public string? Cnpj { get; private set; }
    public string? Contact { get; private set; }
    public Address Address { get; private set; } = null!;

    private Customer() { }

    public Customer(string name, string cnpj, string contact, Address address)
    {
        Validate(name, cnpj, contact, address);
        Name = name;
        Cnpj = ValueObjects.Cnpj.Normalize(cnpj);
        Contact = CellPhone.Normalize(contact);
        Address = address;
    }

    public void Update(string name, string cnpj, string contact, Address address)
    {
        Validate(name, cnpj, contact, address);
        Name = name;
        Cnpj = ValueObjects.Cnpj.Normalize(cnpj);
        Contact = CellPhone.Normalize(contact);
        Address = address;
    }

    private static void Validate(string name, string cnpj, string contact, Address address)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do cliente não pode ser nulo ou vazio.");
        if (!ValueObjects.Cnpj.IsValid(cnpj))
            throw new DomainException("O CNPJ é inválido.");
        if (!CellPhone.IsValid(contact))
            throw new DomainException("O celular do contato é inválido.");
        if (address is null)
            throw new DomainException("O endereço não pode ser nulo ou vazio.");
    }
}

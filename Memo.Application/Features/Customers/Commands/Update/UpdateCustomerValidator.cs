using FluentValidation;
using Memo.Domain.ValueObjects;

namespace Memo.Application.Features.Customers.Commands.Update;

internal sealed class UpdateCustomerValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerValidator()
    {
        RuleFor(customer => customer.Name)
            .NotEmpty().WithMessage("Nome é obrigatório.")
            .MaximumLength(100).WithMessage("Nome deve ter no máximo 100 caracteres.");
        
        RuleFor(customer => customer.Cnpj)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O CNPJ é obrigatório.")
            .Must(Cnpj.IsValid).WithMessage("O CNPJ é inválido.");

        RuleFor(customer => customer.Contact)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O contato é obrigatório.")
            .Must(CellPhone.IsValid).WithMessage("Informe um celular válido, com DDD.");

        RuleFor(customer => customer.Address)
            .NotNull().WithMessage("O endereço é obrigatório.");
        
        RuleFor(customer => customer.Address.PostalCode)
            .NotEmpty().WithMessage("O CEP é obrigatório.")
            .Must(pc => pc.Length == 8 && pc.All(char.IsDigit))
            .WithMessage("O CEP deve conter 8 dígitos.");

        RuleFor(customer => customer.Address.Number)
            .NotEmpty().WithMessage("O número do endereço é obrigatório.")
            .MaximumLength(20).WithMessage("O número do endereço deve ter no máximo 20 caracteres.");

        RuleFor(customer => customer.Address.Street)
            .NotEmpty().WithMessage("A rua é obrigatória.")
            .MaximumLength(150).WithMessage("A rua deve ter no máximo 150 caracteres.");

        RuleFor(customer => customer.Address.Neighborhood)
            .NotEmpty().WithMessage("O bairro é obrigatório.")
            .MaximumLength(100).WithMessage("O bairro deve ter no máximo 100 caracteres.");

        RuleFor(customer => customer.Address.City)
            .NotEmpty().WithMessage("A cidade é obrigatória.")
            .MaximumLength(100).WithMessage("A cidade deve ter no máximo 100 caracteres.");

        RuleFor(customer => customer.Address.State)
            .IsInEnum().WithMessage("O estado é inválido.");
    }
}
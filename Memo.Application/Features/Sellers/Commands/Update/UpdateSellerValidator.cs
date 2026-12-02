using FluentValidation;

namespace Memo.Application.Features.Sellers.Commands.Update;

internal sealed class UpdateSellerValidator : AbstractValidator<UpdateSellerCommand>
{
    public UpdateSellerValidator()
    {
        RuleFor(seller => seller.Id)
            .NotEmpty().WithMessage("O identificador é obrigatório.");
        
        RuleFor(seller => seller.Name)
            .NotEmpty().WithMessage("Nome é obrigatório.")
            .MaximumLength(100).WithMessage("Nome deve ter no máximo 100 caracteres.");
        
        RuleFor(seller => seller.Login)
            .NotEmpty().WithMessage("O login é obrigatório.")
            .MaximumLength(15).WithMessage("O login deve ter no máximo 15 caracteres.");
        
        RuleFor(seller => seller.Password)
            .NotEmpty().WithMessage("A senha é obrigatória.")
            .MaximumLength(20).WithMessage("A senha deve ter no máximo 20 caracteres.");
    }
}
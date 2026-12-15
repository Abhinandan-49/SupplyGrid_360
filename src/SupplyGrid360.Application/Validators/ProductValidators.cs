using FluentValidation;
using SupplyGrid360.Application.DTOs;

namespace SupplyGrid360.Application.Validators;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.SKU)
            .NotEmpty()
            .MaximumLength(64)
            .Matches("^[A-Za-z0-9_-]+$")
            .WithMessage("SKU may only contain letters, numbers, hyphens, and underscores.");

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .MaximumLength(1000);

        RuleFor(x => x.Category)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.UnitPrice)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.ReorderThreshold)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.ReorderQuantity)
            .GreaterThan(0);
    }
}

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.SKU)
            .NotEmpty()
            .MaximumLength(64)
            .Matches("^[A-Za-z0-9_-]+$")
            .WithMessage("SKU may only contain letters, numbers, hyphens, and underscores.");

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .MaximumLength(1000);

        RuleFor(x => x.Category)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.UnitPrice)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.ReorderThreshold)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.ReorderQuantity)
            .GreaterThan(0);
    }
}

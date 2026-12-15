using FluentValidation;
using SupplyGrid360.Application.DTOs;

namespace SupplyGrid360.Application.Validators;

public sealed class CreatePurchaseOrderLineRequestValidator : AbstractValidator<CreatePurchaseOrderLineRequest>
{
    public CreatePurchaseOrderLineRequestValidator()
    {
        RuleFor(x => x.ProductId)
            .NotEmpty();

        RuleFor(x => x.QuantityOrdered)
            .GreaterThan(0);

        RuleFor(x => x.UnitCost)
            .GreaterThanOrEqualTo(0);
    }
}

public sealed class CreatePurchaseOrderRequestValidator : AbstractValidator<CreatePurchaseOrderRequest>
{
    public CreatePurchaseOrderRequestValidator()
    {
        RuleFor(x => x.OrderNumber)
            .MaximumLength(64);

        RuleFor(x => x.SupplierId)
            .NotEmpty();

        RuleFor(x => x.WarehouseId)
            .NotEmpty();

        RuleFor(x => x.Lines)
            .NotEmpty()
            .WithMessage("A purchase order must contain at least one line item.");

        RuleFor(x => x.Lines)
            .Must(lines => lines.Select(l => l.ProductId).Distinct().Count() == lines.Count)
            .When(x => x.Lines is { Count: > 0 })
            .WithMessage("Duplicate product line items are not allowed in a single purchase order.");

        RuleForEach(x => x.Lines)
            .SetValidator(new CreatePurchaseOrderLineRequestValidator());
    }
}

public sealed class UpdatePurchaseOrderStatusRequestValidator : AbstractValidator<UpdatePurchaseOrderStatusRequest>
{
    public UpdatePurchaseOrderStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum();
    }
}

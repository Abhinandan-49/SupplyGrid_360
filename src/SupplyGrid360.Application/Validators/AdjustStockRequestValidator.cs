using FluentValidation;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Application.Validators;

public sealed class AdjustStockRequestValidator : AbstractValidator<AdjustStockRequest>
{
    public AdjustStockRequestValidator()
    {
        RuleFor(x => x.WarehouseId)
            .NotEmpty();

        RuleFor(x => x.SKU)
            .NotEmpty()
            .MaximumLength(64);

        RuleFor(x => x.Type)
            .IsInEnum();

        RuleFor(x => x.QuantityDelta)
            .NotEqual(0)
            .WithMessage("QuantityDelta cannot be zero.");

        RuleFor(x => x.QuantityDelta)
            .GreaterThan(0)
            .When(x => x.Type == StockTransactionType.Inbound)
            .WithMessage("Inbound stock adjustments require a positive QuantityDelta.");

        RuleFor(x => x.ReferenceCode)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Notes)
            .MaximumLength(500);

        RuleFor(x => x.RowVersion)
            .Must(BeValidBase64OrNull)
            .WithMessage("RowVersion must be a valid Base64 string.");
    }

    private static bool BeValidBase64OrNull(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (value.Length > 128)
        {
            return false;
        }

        Span<byte> buffer = stackalloc byte[value.Length];
        return Convert.TryFromBase64String(value, buffer, out _);
    }
}

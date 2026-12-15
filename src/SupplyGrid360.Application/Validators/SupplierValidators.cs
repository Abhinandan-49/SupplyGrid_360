using FluentValidation;
using SupplyGrid360.Application.DTOs;

namespace SupplyGrid360.Application.Validators;

public sealed class CreateSupplierRequestValidator : AbstractValidator<CreateSupplierRequest>
{
    public CreateSupplierRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.ContactEmail)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(256);

        RuleFor(x => x.LeadTimeDays)
            .InclusiveBetween(0, 365);
    }
}

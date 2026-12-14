using FluentValidation;
using OrderManagement.Application.DTOs;

namespace OrderManagement.Application.Validators
{
    public class UpdateTechnicianRequestValidator : AbstractValidator<UpdateTechnicianRequest>
    {
        public UpdateTechnicianRequestValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Full name is required.")
                .MaximumLength(100).WithMessage("Full name cannot exceed 100 characters.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Email must be a valid email address.")
                .MaximumLength(100).WithMessage("Email cannot exceed 100 characters.");

            RuleFor(x => x.Specialty)
                .MaximumLength(100).WithMessage("Specialty cannot exceed 100 characters.");

            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("Status must be a valid value.");
        }
    }
}

using FluentValidation;
using OrderManagement.Application.DTOs;

namespace OrderManagement.Application.Validators
{
    public class CreateWorkOrderRequestValidator : AbstractValidator<CreateWorkOrderRequest>
    {
        public CreateWorkOrderRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Title is required.")
                .MaximumLength(200).WithMessage("Title cannot exceed 200 characters.");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters.");

            RuleFor(x => x.Priority)
                .IsInEnum().WithMessage("Priority must be a valid value.");

            RuleFor(x => x.TechnicianId)
                .Must(id => !id.HasValue || id.Value != Guid.Empty)
                .WithMessage("TechnicianId must be a valid identifier.");
        }
    }
}

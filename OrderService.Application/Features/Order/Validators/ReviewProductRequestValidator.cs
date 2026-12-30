using FluentValidation;
using OrderService.Application.DTOs.Request;

namespace OrderService.Application.Features.Order.Validators;

public class ReviewProductRequestValidator : AbstractValidator<ReviewProductRequest>
{
    public ReviewProductRequestValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0).WithMessage("Product Id must be greater than 0");

        RuleFor(x => x.Message)
            .MinimumLength(10).WithMessage("The minimum length of the message must be 10");

        RuleFor(x => x.Rate).IsInEnum();
    }
}
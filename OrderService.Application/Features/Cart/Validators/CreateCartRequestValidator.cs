using FluentValidation;
using OrderService.Application.DTOs.Request;

namespace OrderService.Application.Features.Cart.Validators;

public class CreateCartRequestValidator : AbstractValidator<CreateCartRequest>
{
    public CreateCartRequestValidator()
    {
        RuleFor(x => x.MarketId).GreaterThan(0).WithMessage("Market Id must be greater than 0");

        RuleForEach(x => x.CartItemsRequest).ChildRules(item =>
        {
            item.RuleFor(x => x.ProductId)
                .GreaterThan(0).WithMessage("Product Id must be greater than 0");

            item.RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Product quantity must be greater than 0");
        });
    }
}
using FluentValidation;
using OrderService.Application.DTOs.Request;

namespace OrderService.Application.Features.Cart.Validators;

public class AddOrUpdateCartItemRequestValidator : AbstractValidator<AddOrUpdateCartItemRequest>
{
    public AddOrUpdateCartItemRequestValidator()
    {
        RuleForEach(x => x.UpdateOrAddCartItemRequest).ChildRules(item =>
        {
            item.RuleFor(x => x.ProductId)
                .GreaterThan(0).WithMessage("Product Id must be greater than 0");

            item.RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Product quantity must be greater than 0");
        });
    }
}
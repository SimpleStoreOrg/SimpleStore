using FluentValidation;
using OrderService.Application.DTOs.Request;

namespace OrderService.Application.Features.Order.Validators;

public class PayOrderRequestValidator : AbstractValidator<PaymentRequest>
{
    public PayOrderRequestValidator()
    {
        RuleFor(x => x.PayAmount).GreaterThan(0).WithMessage("Payment amount must be greater than 0");
    }
}
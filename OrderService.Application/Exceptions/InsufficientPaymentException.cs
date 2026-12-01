using Microsoft.AspNetCore.Http;

namespace OrderService.Application.Exceptions;

public class InsufficientPaymentException : BaseException
{
    public InsufficientPaymentException() : base("Insufficient payment", StatusCodes.Status400BadRequest)
    {
    }
}
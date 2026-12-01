using Microsoft.AspNetCore.Http;

namespace OrderService.Application.Exceptions;

public class IncorrectOperationException : BaseException
{
    public IncorrectOperationException(string message) : base(message, StatusCodes.Status400BadRequest)
    {
    }
}
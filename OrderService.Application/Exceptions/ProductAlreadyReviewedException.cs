using Microsoft.AspNetCore.Http;

namespace OrderService.Application.Exceptions;

public class ProductAlreadyReviewedException : BaseException
{
    public ProductAlreadyReviewedException() : base("Product is already reviewed", StatusCodes.Status400BadRequest)
    {
    }
}
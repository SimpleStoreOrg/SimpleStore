using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.DTOs.Request;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;

namespace OrderService.Application.Features.Order.Commands;

public record ReviewProductCommand(long OrderId, ReviewProductRequest Request) : IRequest<bool>;

public class ReviewProductCommandHandler : IRequestHandler<ReviewProductCommand, bool>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<ReviewProductCommandHandler> _logger;
    private readonly IHttpContextAccessor _accessor;

    public ReviewProductCommandHandler(
        IOrderServiceDbContext dbContext,
        ILogger<ReviewProductCommandHandler> logger,
        IHttpContextAccessor accessor
    )
    {
        _dbContext = dbContext;
        _logger = logger;
        _accessor = accessor;
    }
    public async Task<bool> Handle(ReviewProductCommand request, CancellationToken cancellationToken)
    {
        var customerIdStr = _accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (customerIdStr == null)
        {
            throw new NotAuthorizedException();
        }
        
        long.TryParse(customerIdStr, out var customerId);

        var reviewed = await _dbContext.ReviewProducts.AnyAsync(
            r => r.OrderId == request.OrderId &&
                 r.ProductId == request.Request.ProductId, cancellationToken);
        if (reviewed)
        {
            throw new ProductAlreadyReviewedException();
        }

        var order = await _dbContext.Orders.Include(o => o.OrderItems)
            .FirstOrDefaultAsync(
                o => o.Id == request.OrderId &&
                     o.CustomerId == customerId &&
                     o.Status == OrderStatus.Completed, cancellationToken);
        
        if (order == null)
        {
            throw new OrderNotFoundException();
        }

        var productExists = order.OrderItems.Any(o => o.ProductId == request.Request.ProductId);
        
        if (!productExists)
        {
            throw new ProductNotFoundException();
        }

        var reviewProduct = new ReviewProductEntity
        {
            OrderId = order.Id,
            ProductId = request.Request.ProductId,
            MarketId = order.MarketId,
            CustomerId = customerId,
            Rate = request.Request.Rate,
            Message = request.Request.Message,
            CreatedAt = DateTime.UtcNow
        };

        await _dbContext.ReviewProducts.AddAsync(reviewProduct, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }
}
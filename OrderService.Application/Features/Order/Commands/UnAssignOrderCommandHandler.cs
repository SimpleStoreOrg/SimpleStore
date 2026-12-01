using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.DTOs.Response;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Application.StateManager;
using OrderService.Domain.Enums;

namespace OrderService.Application.Features.Order.Commands;

public record UnAssignOrderCommand(long Id) : IRequest<OrderResponse>;

public class UnAssignOrderCommandHandler : IRequestHandler<UnAssignOrderCommand, OrderResponse>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<UnAssignOrderCommandHandler> _logger;
    private readonly IHttpContextAccessor _accessor;
    
    public UnAssignOrderCommandHandler(
        IOrderServiceDbContext dbContext,
        ILogger<UnAssignOrderCommandHandler> logger, 
        IHttpContextAccessor accessor)
    {
        _dbContext = dbContext;
        _logger = logger;
        _accessor = accessor;
    }
    public async Task<OrderResponse> Handle(UnAssignOrderCommand request, CancellationToken cancellationToken)
    {
        var shopperAssistantIdStr = _accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (shopperAssistantIdStr == null)
        {
            throw new NotAuthorizedException();
        }

        long.TryParse(shopperAssistantIdStr, out var shopperAssistantId);

        var order = await _dbContext.Orders.Include(o=>o.OrderItems).FirstOrDefaultAsync(
            o => o.Id == request.Id && o.ShopperAssistantId == shopperAssistantId, cancellationToken);
        if (order == null)
        {
            throw new OrderNotFoundException();
        }

        if (order.Status != OrderStatus.Accepted &&
            order.Status != OrderStatus.Collecting &&
            order.Status != OrderStatus.ReadyToGo)
        {
            throw new IncorrectOperationException("Only Accepted, Collecting and Ready to go orders can be unassigned");
        }

        var machine = new OrderStatusMachine(order);
        machine.Fire(OrderTrigger.UnAssign);
        
        order.ShopperAssistantId = null;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new OrderResponse
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            ShopperAssistantId = order.ShopperAssistantId,
            MarketId = order.MarketId,
            Status = order.Status,
            OrderItems = order.OrderItems.Select(oi => new OrderItemsResponse
            {
                Id = oi.Id,
                OrderId = oi.OrderId,
                MarketId = oi.MarketId,
                ProductId = oi.ProductId,
                Price = oi.Price,
                Quantity = oi.Quantity,
                TotalItemPrice = oi.TotalItemPrice
            }).ToList(),
            TotalPrice = order.TotalPrice,
            CreatedAt = order.CreatedAt,
        };
    }
}
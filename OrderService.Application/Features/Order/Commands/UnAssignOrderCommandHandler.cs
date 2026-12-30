using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.DTOs.Response;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Application.Services;
using OrderService.Application.StateManager;

namespace OrderService.Application.Features.Order.Commands;

public record UnAssignOrderCommand(long Id) : IRequest<OrderResponse>;

public class UnAssignOrderCommandHandler : IRequestHandler<UnAssignOrderCommand, OrderResponse>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<UnAssignOrderCommandHandler> _logger;
    private readonly IHttpContextAccessor _accessor;
    private readonly OrderNotificationService _notificationService;
    public UnAssignOrderCommandHandler(
        IOrderServiceDbContext dbContext,
        ILogger<UnAssignOrderCommandHandler> logger, 
        IHttpContextAccessor accessor,
        OrderNotificationService notificationService)
    {
        _dbContext = dbContext;
        _logger = logger;
        _accessor = accessor;
        _notificationService = notificationService;
    }
    public async Task<OrderResponse> Handle(UnAssignOrderCommand request, CancellationToken cancellationToken)
    {
        var shopperAssistantIdStr = _accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (shopperAssistantIdStr == null)
        {
            _logger.LogWarning("User is not Authorized");
            throw new NotAuthorizedException();
        }

        long.TryParse(shopperAssistantIdStr, out var shopperAssistantId);

        var order = await _dbContext.Orders.Include(o=>o.OrderItems).FirstOrDefaultAsync(
            o => o.Id == request.Id && o.ShopperAssistantId == shopperAssistantId, cancellationToken);
        if (order == null)
        {
            _logger.LogWarning("Order with Id {Id} not found", request.Id);
            throw new OrderNotFoundException();
        }

        var machine = new OrderStatusMachine(order);
        machine.Fire(OrderTrigger.UnAssign);
        
        order.UpdatedAt = DateTime.UtcNow;

        _logger.LogInformation("Order {OrderId} is unassigned by shAssistant {id}", request.Id, shopperAssistantId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.NotifyOrderStatusAsync(order);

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
            UpdatedAt = order.UpdatedAt
        };
    }
}
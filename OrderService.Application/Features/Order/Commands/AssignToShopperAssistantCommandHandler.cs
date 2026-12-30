using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Application.DTOs.Response;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Application.Services;
using OrderService.Application.StateManager;
using OrderService.Domain.Enums;

namespace OrderService.Application.Features.Order.Commands;

public record AssignToShopperAssistantCommand(long OrderId) : IRequest<OrderResponse>;

public class AssignToShopperAssistantCommandHandler : IRequestHandler<AssignToShopperAssistantCommand, OrderResponse>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<AssignToShopperAssistantCommandHandler> _logger;
    private readonly IHttpContextAccessor _accessor;
    private readonly TotalOrderCount _count;
    private readonly OrderNotificationService _notificationService;

    public AssignToShopperAssistantCommandHandler(
        IOrderServiceDbContext dbContext,
        ILogger<AssignToShopperAssistantCommandHandler> logger, 
        IHttpContextAccessor accessor,
        IOptions<TotalOrderCount> count,
        OrderNotificationService notificationService)
    {
        _dbContext = dbContext;
        _logger = logger;
        _accessor = accessor;
        _count = count.Value;
        _notificationService = notificationService;
    }
    public async Task<OrderResponse> Handle(AssignToShopperAssistantCommand request, CancellationToken cancellationToken)
    {
        var shAssistantIdStr = _accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (shAssistantIdStr == null)
        {
            _logger.LogWarning("User is not Authorized");
            throw new NotAuthorizedException();
        }
        
        long.TryParse(shAssistantIdStr, out var shAssistantId);

        var marketIdStr = _accessor.HttpContext?.User.FindFirst("MarketId")?.Value;
        if (marketIdStr == null)
        {
            _logger.LogWarning("Market Id not found fro shAssistant Id: {Id}", shAssistantId);
            throw new NotAuthorizedException();
        }
        
        long.TryParse(marketIdStr, out var marketId);

        var unassignedOrder = await _dbContext.Orders.AnyAsync(
            o => o.ShopperAssistantId == shAssistantId && o.Status == OrderStatus.UnAssigned, cancellationToken);
        if (unassignedOrder)
        {
            _logger.LogWarning("Working time has finished for the shAssistant Id: {Id}", shAssistantId);
            throw new IncorrectOperationException("Your working time has finished");
        }

        var order = await _dbContext.Orders.Include(o=>o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId && o.MarketId == marketId, cancellationToken);
        
        if (order == null)
        {
            _logger.LogWarning("Order with Id {Id} not found", request.OrderId);
            throw new OrderNotFoundException();
        }
        
        if (order.Status != OrderStatus.New && order.Status != OrderStatus.UnAssigned)
        {
            _logger.LogWarning("Order with Id {Id} already assigned", order.Id);
            throw new OrderAlreadyAssignedException();
        }
        
        var totalCount = await _dbContext.Orders.CountAsync(o =>
            o.ShopperAssistantId == shAssistantId &&
            (o.Status == OrderStatus.Accepted ||
             o.Status == OrderStatus.Collecting), cancellationToken);
        
        if (totalCount >= _count.TotalCount)
        {
            _logger.LogWarning("ShAssistant with Id {Id} has order limit", shAssistantId);
            throw new ShAssistantOrderLimitException();
        }

        var stateMachine = new OrderStatusMachine(order);
        stateMachine.Fire(OrderTrigger.Accept);

        order.ShopperAssistantId = shAssistantId;
        order.UpdatedAt = DateTime.UtcNow;

        _logger.LogInformation("Order {OrderId} is assigned to shAssistant {Id} successfully", order.Id, shAssistantId);
        
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.NotifyOrderStatusAsync(order);

        return new OrderResponse
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            MarketId = order.MarketId,
            ShopperAssistantId = order.ShopperAssistantId,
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
            UpdatedAt = order.UpdatedAt,
            CompletedAt = order.CompletedAt
        };
    }
}

public class TotalOrderCount
{
    public int TotalCount { get; set; }
}
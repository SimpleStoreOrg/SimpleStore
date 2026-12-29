using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.DTOs.Request;
using OrderService.Application.DTOs.Response;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Application.Services;
using OrderService.Application.StateManager;
using OrderService.Domain.Enums;

namespace OrderService.Application.Features.Order.Commands;

public record PayOrderCommand(long OrderId, PaymentRequest Request) : IRequest<PaymentResponse>;

public class PayOrderCommandHandler : IRequestHandler<PayOrderCommand, PaymentResponse>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<PayOrderCommandHandler> _logger;
    private readonly OrderNotificationService _notificationService;
    private readonly IHttpContextAccessor _accessor;

    public PayOrderCommandHandler(
        IOrderServiceDbContext dbContext,
        ILogger<PayOrderCommandHandler> logger,
        OrderNotificationService notificationService, 
        IHttpContextAccessor accessor)
    {
        _dbContext = dbContext;
        _logger = logger;
        _notificationService = notificationService;
        _accessor = accessor;
    }
    public async Task<PaymentResponse> Handle(PayOrderCommand request, CancellationToken cancellationToken)
    {
        var shopperAssistantIdStr = _accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (shopperAssistantIdStr == null)
        {
            _logger.LogWarning("User is not Authorized");
            throw new NotAuthorizedException();
        }

        long.TryParse(shopperAssistantIdStr, out var shopperAssistantId);
        
        var order = await _dbContext.Orders.FirstOrDefaultAsync(
            o => o.Id == request.OrderId &&
                 o.ShopperAssistantId == shopperAssistantId &&
                 o.Status == OrderStatus.ReadyToGo, cancellationToken);
        
        if (order == null)
        {
            _logger.LogWarning("Order with Id {Id} not found", request.OrderId);
            throw new OrderNotFoundException();
        }

        if (request.Request.PayAmount < order.TotalPrice)
        {
            _logger.LogWarning("Insufficient payment for order {id}", request.OrderId);
            throw new InsufficientPaymentException();
        }

        var change = request.Request.PayAmount - order.TotalPrice;

        order.IsPaid = true;

        var machine = new OrderStatusMachine(order);
        machine.Fire(OrderTrigger.Pay);

        _logger.LogInformation("Order is paid successfully");
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.NotifyOrderStatusAsync(order);

        _logger.LogInformation("Payment successful");

        return new PaymentResponse
        {
            Id = request.OrderId,
            TotalPrice = order.TotalPrice,
            PaidAmount = request.Request.PayAmount,
            Change = change
        };
    }
}
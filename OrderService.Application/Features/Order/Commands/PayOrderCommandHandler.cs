using MediatR;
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

    public PayOrderCommandHandler(
        IOrderServiceDbContext dbContext,
        ILogger<PayOrderCommandHandler> logger,
        OrderNotificationService notificationService)
    {
        _dbContext = dbContext;
        _logger = logger;
        _notificationService = notificationService;
    }
    public async Task<PaymentResponse> Handle(PayOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _dbContext.Orders.FirstOrDefaultAsync(
            o => o.Id == request.OrderId && o.Status == OrderStatus.ReadyToGo, cancellationToken);
        if (order == null)
        {
            throw new OrderNotFoundException();
        }

        if (request.Request.PayAmount < order.TotalPrice)
        {
            throw new InsufficientPaymentException();
        }

        var change = request.Request.PayAmount - order.TotalPrice;

        order.IsPaid = true;

        var machine = new OrderStatusMachine(order);
        machine.Fire(OrderTrigger.Pay);
        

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
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Application.Interfaces.External;
using OrderService.Application.Services;
using OrderService.Application.StateManager;

namespace OrderService.Application.Features.Order.Commands;

public record CancelOrderByCustomerCommand(long Id) : IRequest<bool>;

public class CancelOrderByCustomerCommandHandler : IRequestHandler<CancelOrderByCustomerCommand, bool>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<CancelOrderByCustomerCommandHandler> _logger;
    private readonly IHttpContextAccessor _accessor;
    private readonly IProductApi _productApi;
    private readonly OrderNotificationService _notificationService;
    
    public CancelOrderByCustomerCommandHandler(
        IOrderServiceDbContext dbContext,
        ILogger<CancelOrderByCustomerCommandHandler> logger, 
        IHttpContextAccessor accessor,
        IProductApi productApi,
        OrderNotificationService notificationService)
    {
        _dbContext = dbContext;
        _logger = logger;
        _accessor = accessor;
        _productApi = productApi;
        _notificationService = notificationService;
    }
    public async Task<bool> Handle(CancelOrderByCustomerCommand request, CancellationToken cancellationToken)
    {
        var customerIdStr = _accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdStr == null)
        {
            _logger.LogWarning("User is not Authorized");
            throw new NotAuthorizedException();
        }

        long.TryParse(customerIdStr, out var customerId);

        var order = await _dbContext.Orders.Include(o=>o.OrderItems).FirstOrDefaultAsync(
            o => o.Id == request.Id && o.CustomerId == customerId, cancellationToken);
        if (order == null)
        {
            _logger.LogWarning("Order with Id {Id} not found", request.Id);
            throw new OrderNotFoundException();
        }
        
        var machine = new OrderStatusMachine(order);
        machine.Fire(OrderTrigger.CancelByCustomer);
        
        var token = _accessor.HttpContext?.Request.Headers["Authorization"].ToString();
        if (token == null)
        {
            throw new NotAuthorizedException();
        }
        
        foreach (var item in order.OrderItems)
        {
            await _productApi.UpdateStock(item.ProductId, new IProductApi.UpdateStockRequest
            {
                Quantity = -item.Quantity
            }, token);
        }

        _logger.LogInformation("Order {OrderId} is cancelled by Customer {Id} successfully", order.Id, customerId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.NotifyOrderStatusAsync(order);
        
        return true;
    }
}
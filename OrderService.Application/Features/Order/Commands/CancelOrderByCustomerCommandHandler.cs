using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Application.Interfaces.External;
using OrderService.Application.StateManager;
using OrderService.Domain.Enums;

namespace OrderService.Application.Features.Order.Commands;

public record CancelOrderByCustomerCommand(long Id) : IRequest<bool>;

public class CancelOrderByCustomerCommandHandler : IRequestHandler<CancelOrderByCustomerCommand, bool>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<CancelOrderByCustomerCommandHandler> _logger;
    private readonly IHttpContextAccessor _accessor;
    private readonly IProductApi _productApi;
    private readonly IOptions<CustomerCancellation> _cancellation;
    
    public CancelOrderByCustomerCommandHandler(
        IOrderServiceDbContext dbContext,
        ILogger<CancelOrderByCustomerCommandHandler> logger, 
        IHttpContextAccessor accessor,
        IProductApi productApi,
        IOptions<CustomerCancellation> cancellation)
    {
        _dbContext = dbContext;
        _logger = logger;
        _accessor = accessor;
        _productApi = productApi;
        _cancellation = cancellation;
    }
    public async Task<bool> Handle(CancelOrderByCustomerCommand request, CancellationToken cancellationToken)
    {
        var customerIdStr = _accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdStr == null)
        {
            throw new NotAuthorizedException();
        }

        long.TryParse(customerIdStr, out var customerId);

        var order = await _dbContext.Orders.Include(o=>o.OrderItems).FirstOrDefaultAsync(
            o => o.Id == request.Id && o.CustomerId == customerId, cancellationToken);
        if (order == null)
        {
            throw new OrderNotFoundException();
        }
        
        var period = _cancellation.Value.CancellationCountPeriod;
         
        var now = DateTime.UtcNow;
        DateTime startDate = default;

        if (order.Status == OrderStatus.New || order.Status == OrderStatus.Accepted)
        {
            var machine = new OrderStatusMachine(order);
            machine.Fire(OrderTrigger.CancelByCustomer);
        }
        else
        {
            if (period.DurationType == DurationType.Year)
            {
                startDate = now.AddYears(-period.Duration);
            }
            else if (period.DurationType == DurationType.Month)
            {
                startDate = now.AddMonths(-period.Duration);
            }
            else if (period.DurationType == DurationType.Week)
            {
                startDate = now.AddDays(-7 * period.Duration);
            }
            else if (period.DurationType == DurationType.Day)
            {
                startDate = now.AddDays(-period.Duration);
            }
            
            var completedOrders = await _dbContext.Orders.CountAsync(
                o => o.CustomerId == customerId && o.Status == OrderStatus.Completed && o.CompletedAt >= startDate &&
                     o.CompletedAt <= now, cancellationToken);
            
            if (completedOrders >= period.CompletedOrderCount)
            {
                var machine = new OrderStatusMachine(order);
                machine.Fire(OrderTrigger.CancelByCustomer);
            }
            
            else
            {
                throw new IncorrectOperationException(
                    $"Only New status orders can be cancelled. You need at least {period.CompletedOrderCount}" +
                    $" completed orders within {period.Duration} {period.DurationType} to cancel in any position");
            }
        }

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

        await _dbContext.SaveChangesAsync(cancellationToken);
        
        return true;
    }
}

public class CustomerCancellation
{
    public CancellationCountPeriod CancellationCountPeriod { get; set; }
}

public class CancellationCountPeriod
{
    public DurationType DurationType { get; set; }

    public int Duration { get; set; }
    
    public int CompletedOrderCount { get; set; }
}
public enum DurationType 
{ 
    Year, Month, Week, Day
}
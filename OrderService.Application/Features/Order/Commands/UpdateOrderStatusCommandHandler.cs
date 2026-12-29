using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Application.Services;
using OrderService.Application.StateManager;

namespace OrderService.Application.Features.Order.Commands;

public record UpdateOrderStatusCommand(long OrderId, OrderTrigger Trigger) : IRequest<bool>;

public class UpdateOrderStatusCommandHandler : IRequestHandler<UpdateOrderStatusCommand, bool>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<UpdateOrderStatusCommandHandler> _logger;
    private readonly IHttpContextAccessor _accessor;
    private readonly OrderNotificationService _notificationService;
    public UpdateOrderStatusCommandHandler(
        IOrderServiceDbContext dbContext,
        ILogger<UpdateOrderStatusCommandHandler> logger,
        IHttpContextAccessor accessor,
        OrderNotificationService notificationService)
    {
        _dbContext = dbContext;
        _logger = logger;
        _accessor = accessor;
        _notificationService = notificationService;
    }
    public async Task<bool> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
    {
        if (request.Trigger != OrderTrigger.StartCollecting && request.Trigger != OrderTrigger.FinishCollecting)
        {
            _logger.LogWarning("Only start collecting and finish collecting is allowed");
            throw new IncorrectOperationException($"Requested {request.Trigger} is not allowed in this endpoint");
        }
        
        var shAssistantIdStr = _accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (shAssistantIdStr == null)
        {
            _logger.LogWarning("User is not Authorized");
            throw new NotAuthorizedException();
        }

        long.TryParse(shAssistantIdStr, out var shAssistantId);

        var order = await _dbContext.Orders.FirstOrDefaultAsync(
            o => o.Id == request.OrderId && o.ShopperAssistantId == shAssistantId, cancellationToken);
        
        if (order == null)
        {
            _logger.LogWarning("Order with Id {Id} not found", request.OrderId);
            throw new OrderNotFoundException();
        }

        var stateMachine = new OrderStatusMachine(order);
        stateMachine.Fire(request.Trigger);

        order.UpdatedAt = DateTime.UtcNow;

        _logger.LogInformation("Status is updated successfully for order {id}", request.OrderId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.NotifyOrderStatusAsync(order);

        return true;
    }
}
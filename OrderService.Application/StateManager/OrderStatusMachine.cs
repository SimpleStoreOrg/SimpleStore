using OrderService.Application.Exceptions;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using Stateless;

namespace OrderService.Application.StateManager;

public class OrderStatusMachine
{
    private readonly OrderEntity _order;
    private readonly StateMachine<OrderStatus, OrderTrigger> _machine;

    public OrderStatusMachine(OrderEntity orderEntity)
    {
        _order = orderEntity;

        _machine = new StateMachine<OrderStatus, OrderTrigger>(() => _order.Status,
            newStatus => _order.Status = newStatus);

        _machine.Configure(OrderStatus.New)
            .Permit(OrderTrigger.Accept, OrderStatus.Accepted)
            .Permit(OrderTrigger.CancelByMarket, OrderStatus.CancelledByMarket)
            .Permit(OrderTrigger.CancelByCustomer, OrderStatus.CancelledByCustomer);

        _machine.Configure(OrderStatus.Accepted)
            .Permit(OrderTrigger.StartCollecting, OrderStatus.Collecting)
            .Permit(OrderTrigger.CancelByMarket, OrderStatus.CancelledByMarket)
            .Permit(OrderTrigger.UnAssign, OrderStatus.UnAssigned)
            .Permit(OrderTrigger.CancelByCustomer, OrderStatus.CancelledByCustomer);

        _machine.Configure(OrderStatus.Collecting)
            .Permit(OrderTrigger.FinishCollecting, OrderStatus.ReadyToGo)
            .Permit(OrderTrigger.CancelByMarket, OrderStatus.CancelledByMarket)
            .Permit(OrderTrigger.UnAssign, OrderStatus.UnAssigned)
            .Permit(OrderTrigger.CancelByCustomer, OrderStatus.CancelledByCustomer);

        _machine.Configure(OrderStatus.ReadyToGo)
            .PermitIf(OrderTrigger.Pay, OrderStatus.Completed, 
                () => _order.IsPaid, "Order must be paid")
            .Permit(OrderTrigger.CancelByMarket, OrderStatus.CancelledByMarket)
            .Permit(OrderTrigger.CancelByCustomer, OrderStatus.CancelledByCustomer);

        _machine.Configure(OrderStatus.Completed)
            .OnEntry(() => _order.CompletedAt = DateTime.UtcNow);

        _machine.Configure(OrderStatus.UnAssigned)
            .Permit(OrderTrigger.Accept, OrderStatus.Accepted)
            .Permit(OrderTrigger.CancelByMarket, OrderStatus.CancelledByMarket);
    }

    public void Fire(OrderTrigger trigger)
    {
        if (trigger == OrderTrigger.Pay && _order.Status == OrderStatus.ReadyToGo && !_order.IsPaid)
        {
            throw new IncorrectOperationException("Order must be paid");
        }
        
        if (!_machine.CanFire(trigger))
        {
            throw new IncorrectOperationException($"Incorrect {trigger} when status is {_order.Status}");
        }
        _machine.Fire(trigger);
    }
}
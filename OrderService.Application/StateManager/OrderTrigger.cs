namespace OrderService.Application.StateManager;

public enum OrderTrigger
{
    Accept,
    StartCollecting,
    FinishCollecting,
    Pay,
    UnAssign,
    CancelByCustomer,
    CancelByMarket
}
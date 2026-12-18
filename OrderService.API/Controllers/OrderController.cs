using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Application.DTOs.Request;
using OrderService.Application.Features.Order.Commands;
using OrderService.Application.Features.Order.Queries;
using OrderService.Application.StateManager;
using OrderService.Domain.Enums;

namespace OrderService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrderController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrderController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize(Roles = "Admin, MarketAdmin, Customer, ShopperAssistant")]
    [HttpGet]
    public async Task<IActionResult> GetOrdersAsync(
        [FromQuery] int? pageNumber,
        [FromQuery] int? pageSize,
        [FromQuery] OrderStatus? status,
        [FromQuery] DateTime? createdAtFrom,
        [FromQuery] DateTime? createdAtTo)
    {
        var result = await _mediator.Send(new GetOrdersQuery(
            pageNumber,
            pageSize,
            status,
            createdAtFrom,
            createdAtTo));
        
        return Ok(result);
    }

    [Authorize(Roles = "Admin, MarketAdmin, Customer, ShopperAssistant")]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrderDetailsAsync(long id)
    {
        var result = await _mediator.Send(new GetOrderDetailsQuery(id));
        return Ok(result);
    }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<IActionResult> CreateOrderAsync()
    {
        var result = await _mediator.Send(new CreateOrderCommand());
        return Ok(result);
    }
    
    [Authorize(Roles = "Customer")]
    [HttpPost("{id}/reorder")]
    public async Task<IActionResult> ReorderAsync(long id)
    {
        var result = await _mediator.Send(new ReorderCommand(id));
        return Ok(result);
    }
    
    [Authorize(Roles = "ShopperAssistant")]
    [HttpPut("assign-assistant")]
    public async Task<IActionResult> AssignToShopperAssistantAsync(long id)
    {
        var result = await _mediator.Send(new AssignToShopperAssistantCommand(id));
        return Ok(result);
    }
    
    [Authorize(Roles = "ShopperAssistant")]
    [HttpPut("update-status")]
    public async Task<IActionResult> UpdateOrderStatusAsync(long id, [FromBody] OrderTrigger trigger)
    {
        var result = await _mediator.Send(new UpdateOrderStatusCommand(id, trigger));
        return Ok(result);
    }
    
    [Authorize(Roles = "ShopperAssistant")]
    [HttpPut("unassign-order")]
    public async Task<IActionResult> UnassignOrderAsync(long id)
    {
        var result = await _mediator.Send(new UnAssignOrderCommand(id));
        return Ok(result);
    }
    
    [Authorize(Roles = "ShopperAssistant")]
    [HttpPost("{id}/pay")]
    public async Task<IActionResult> PayAsync(long id, PaymentRequest request)
    {
        var result = await _mediator.Send(new PayOrderCommand(id, request));
        return Ok(result);
    }
    
    [Authorize(Roles = "ShopperAssistant")]
    [HttpPut("{id}/cancel-by-market")]
    public async Task<IActionResult> CancelByMarketAsync(long id)
    {
        var result = await _mediator.Send(new CancelOrderByMarketCommand(id));
        return Ok(result);
    }
    
    [Authorize(Roles = "Customer")]
    [HttpPut("{id}/cancel-by-customer")]
    public async Task<IActionResult> CancelByCustomerAsync(long id)
    {
        var result = await _mediator.Send(new CancelOrderByCustomerCommand(id));
        return Ok(result);
    }
    
    [Authorize(Roles = "Customer")]
    [HttpPost("{id}/review-product")]
    public async Task<IActionResult> ReviewProductAsync(long id, ReviewProductRequest request)
    {
        var result = await _mediator.Send(new ReviewProductCommand(id, request));
        return Ok(result);
    }
}
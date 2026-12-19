using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Application.Features.Report.Queries;

namespace OrderService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportController : ControllerBase
{
    private readonly IMediator _mediator;

    public ReportController(IMediator mediator)
    {
        _mediator = mediator;
    }
    
    [Authorize(Roles = "MarketAdmin")]
    [HttpGet]
    public async Task<IActionResult> GetOrdersAsync(
        [FromQuery] DateTime? createdAtFrom,
        [FromQuery] DateTime? createdAtTo)
    {
        var result = await _mediator.Send(new GetSalesQuery(
            createdAtFrom,
            createdAtTo));
        
        return Ok(result);
    }
}
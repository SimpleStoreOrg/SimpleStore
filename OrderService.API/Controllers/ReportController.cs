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
    [HttpGet("sales")]
    public async Task<IActionResult> GetSalesAsync(
        [FromQuery] DateTime? createdAtFrom,
        [FromQuery] DateTime? createdAtTo)
    {
        var result = await _mediator.Send(new GetSalesQuery(
            createdAtFrom,
            createdAtTo));
        
        return Ok(result);
    }
    
    [Authorize(Roles = "MarketAdmin")]
    [HttpGet("reviews")]
    public async Task<IActionResult> GetReviewsAsync(
        [FromQuery] int? pageNumber,
        [FromQuery] int? pageSize,
        [FromQuery] DateTime? createdAtFrom,
        [FromQuery] DateTime? createdAtTo)
    {
        var result = await _mediator.Send(new GetReviewsQuery(
            pageNumber,
            pageSize,
            createdAtFrom, 
            createdAtTo));
        
        return Ok(result);
    }
    
    [Authorize(Roles = "MarketAdmin")]
    [HttpGet("top-products")]
    public async Task<IActionResult> GetTopProductsAsync(
        [FromQuery] int? pageNumber = null,
        [FromQuery] int? pageSize = null,
        [FromQuery] long[]? categoryIds = null,
        [FromQuery] DateTime? createdAtFrom = null,
        [FromQuery] DateTime? createdAtTo = null)
    {
        var result = await _mediator.Send(new GetTopProductsByCategoryQuery(
            pageNumber,
            pageSize,
            categoryIds,
            createdAtFrom,
            createdAtTo));
        
        return Ok(result);
    }
}
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.DTOs.Response;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Domain.Enums;

namespace OrderService.Application.Features.Report.Queries;

public record GetSalesQuery(DateTime? CreatedAtFrom = null, DateTime? CreatedAtTo = null)
    : IRequest<TotalSalesResponse>;

public class GetSalesQueryHandler : IRequestHandler<GetSalesQuery, TotalSalesResponse>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<GetSalesQueryHandler> _logger;
    private readonly IHttpContextAccessor _accessor;

    public GetSalesQueryHandler(
        IOrderServiceDbContext dbContext,
        ILogger<GetSalesQueryHandler> logger, 
        IHttpContextAccessor accessor)
    {
        _dbContext = dbContext;
        _logger = logger;
        _accessor = accessor;
    }
    public async Task<TotalSalesResponse> Handle(GetSalesQuery request, CancellationToken cancellationToken)
    {
        var marketIdStr = _accessor.HttpContext?.User.FindFirst("MarketId")?.Value;
        if (marketIdStr == null)
        {
            _logger.LogWarning("User is not Authorized");
            throw new NotAuthorizedException();
        }

        long.TryParse(marketIdStr, out var marketId);

        var query = _dbContext.Orders
            .Where(o => o.OrderItems.Any(oi => oi.MarketId == marketId) &&
                        o.Status == OrderStatus.Completed).AsQueryable();

        if (!request.CreatedAtFrom.HasValue && !request.CreatedAtTo.HasValue)
        {
            query = query.Where(o =>
                o.CreatedAt >= DateTime.UtcNow.Date && o.CreatedAt <= DateTime.UtcNow);
        }
        else
        {
            if (request.CreatedAtFrom.HasValue)
            {
                query = query.Where(o => o.CreatedAt >= request.CreatedAtFrom.Value);
            }
                    
            if (request.CreatedAtTo.HasValue)
            {
                query = query.Where(o => o.CreatedAt <= request.CreatedAtTo.Value);
            }
        }
        
        var totalCount = await query.CountAsync(cancellationToken);

        var totalRevenue = await query.SumAsync(o => o.TotalPrice, cancellationToken);

        return new TotalSalesResponse
        {
            TotalOrders = totalCount,
            TotalRevenue = totalRevenue
        };
    }
}
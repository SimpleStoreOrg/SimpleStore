using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.Common;
using OrderService.Application.DTOs.Response;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;

namespace OrderService.Application.Features.Report.Queries;

public record GetReviewsQuery(
    int? PageNumber = null,
    int? PageSize = null,
    DateTime? CreatedAtFrom = null,
    DateTime? CreatedAtTo = null) : IRequest<Pagination<ReviewResponse>>;

public class GetReviewsQueryHandler : IRequestHandler<GetReviewsQuery, Pagination<ReviewResponse>>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<GetReviewsQueryHandler> _logger;
    private readonly IHttpContextAccessor _accessor;

    public GetReviewsQueryHandler(IOrderServiceDbContext dbContext, ILogger<GetReviewsQueryHandler> logger, IHttpContextAccessor accessor)
    {
        _dbContext = dbContext;
        _logger = logger;
        _accessor = accessor;
    }
    public async Task<Pagination<ReviewResponse>> Handle(GetReviewsQuery request, CancellationToken cancellationToken)
    {
        if (request.PageNumber.HasValue && request.PageNumber.Value <= 0)
        {
            _logger.LogWarning("Page number {PageNumber}, must be greater than 0", request.PageNumber);
            throw new IncorrectPaginationException("Page number must be grater than 0");
        }
        
        if (request.PageSize.HasValue && request.PageSize.Value <= 0)
        {
            _logger.LogWarning("Page size {PageSize}, must be greater than 0", request.PageSize);
            throw new IncorrectPaginationException("Page size must be grater than 0");
        }
        
        var marketIdStr = _accessor.HttpContext?.User.FindFirst("MarketId")?.Value;
        if (marketIdStr == null)
        {
            _logger.LogWarning("User is not Authorized");
            throw new NotAuthorizedException();
        }

        long.TryParse(marketIdStr, out var marketId);

        var query = _dbContext.ReviewProducts
            .Where(r => r.MarketId == marketId).AsQueryable();
        
        if (request.CreatedAtFrom.HasValue)
        {
            query = query.Where(o => o.CreatedAt >= request.CreatedAtFrom.Value);
        }
                    
        if (request.CreatedAtTo.HasValue)
        {
            query = query.Where(o => o.CreatedAt <= request.CreatedAtTo.Value);
        }
        
        var totalCount = await query.CountAsync(cancellationToken);

        if (request.PageNumber.HasValue && request.PageSize.HasValue)
        {
            query = query.Skip((request.PageNumber.Value - 1) * request.PageSize.Value).Take(request.PageSize.Value);
        }

        var reviews = await query.Select(r => new ReviewResponse
        {
            Id = r.Id,
            OrderId = r.OrderId,
            ProductId = r.ProductId,
            MarketId = r.MarketId,
            CustomerId = r.CustomerId,
            Rate = r.Rate,
            Message = r.Message,
            CreatedAt = r.CreatedAt
        }).ToListAsync(cancellationToken);

        return new Pagination<ReviewResponse>
        {
            Items = reviews,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}
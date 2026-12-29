using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.Common;
using OrderService.Application.DTOs.Response;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Application.Interfaces.External;

namespace OrderService.Application.Features.Report.Queries;
public record GetTopProductsByCategoryQuery(
    int? PageNumber = null,
    int? PageSize = null,
    long[]? CategoryIds = null,
    DateTime? CreatedAtFrom = null,
    DateTime? CreatedAtTo = null)
    : IRequest<Pagination<TopProductsByCategoryResponse>>;

public class GetTopProductsByCategoryQueryHandler : IRequestHandler<GetTopProductsByCategoryQuery,
    Pagination<TopProductsByCategoryResponse>>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly IProductApi _productApi;
    private readonly IHttpContextAccessor _accessor;
    private readonly ILogger<GetTopProductsByCategoryQueryHandler> _logger;

    public GetTopProductsByCategoryQueryHandler(IOrderServiceDbContext dbContext,
        IProductApi productApi,
        ILogger<GetTopProductsByCategoryQueryHandler> logger, 
        IHttpContextAccessor accessor)
    {
        _dbContext = dbContext;
        _productApi = productApi;
        _accessor = accessor;
        _logger = logger;
    }

    public async Task<Pagination<TopProductsByCategoryResponse>> Handle(GetTopProductsByCategoryQuery request,
        CancellationToken cancellationToken)
    {
        if (request.PageNumber.HasValue && request.PageNumber.Value <= 0)
        {
            _logger.LogWarning("Page number {PageNumber}, must be greater than 0", request.PageNumber);
            throw new IncorrectPaginationException("Page number must be greater than 0.");
        }

        if (request.PageSize.HasValue && request.PageSize.Value <= 0)
        {
            _logger.LogWarning("Page size {PageSize}, must be greater than 0", request.PageSize);
            throw new IncorrectPaginationException("Page size must be greater than 0.");
        }
        
        var marketIdStr = _accessor.HttpContext?.User.FindFirst("MarketId")?.Value;
        if (marketIdStr == null)
        {
            _logger.LogWarning("User is not Authorized");
            throw new NotAuthorizedException();
        }

        long marketId = long.Parse(marketIdStr);

        var salesQuery = _dbContext.OrderItems.Include(oi => oi.Order)
            .Where(oi => oi.MarketId == marketId);
        
        if (!request.CreatedAtFrom.HasValue && !request.CreatedAtTo.HasValue)
        {
            salesQuery = salesQuery.Where(oi =>
                oi.Order.CreatedAt >= DateTime.UtcNow.Date && oi.Order.CreatedAt < DateTime.UtcNow.Date.AddDays(1));
        }
        
        if (request.CreatedAtFrom.HasValue)
        {
            salesQuery = salesQuery.Where(oi => oi.Order.CreatedAt >= request.CreatedAtFrom.Value);
        }

        if (request.CreatedAtTo.HasValue)
        {
            salesQuery = salesQuery.Where(oi => oi.Order.CreatedAt <= request.CreatedAtTo.Value);
        }
        
        var sales = await salesQuery
            .GroupBy(oi => oi.ProductId)
            .Select(o => new TopProductsResponse
            {
                ProductId = o.Key,
                SoldQuantity = o.Sum(x => x.Quantity)
            })
            .OrderByDescending(o => o.SoldQuantity)
            .ToListAsync(cancellationToken);

        var categories = new List<TopProductsByCategoryResponse>();
        
        var token = _accessor.HttpContext?.Request.Headers["Authorization"].ToString();
        if (token == null)
        {
            _logger.LogWarning("User is not Authorized");
            throw new NotAuthorizedException();
        }

        foreach (var sale in sales)
        {
            var product = await _productApi.GetProductById(sale.ProductId, token);

            var category = categories.FirstOrDefault(c => c.CategoryId == product.CategoryId);

            if (category == null)
            {
                category = new TopProductsByCategoryResponse
                {
                    CategoryId = product.CategoryId,
                    Products = new List<TopProductsResponse>()
                };
                categories.Add(category);
            }

            category.Products.Add(new TopProductsResponse
            {
                ProductId = sale.ProductId,
                ProductName = product.Name,
                Price = product.Price,
                SoldQuantity = sale.SoldQuantity
            });
        }

        if (request.CategoryIds != null && request.CategoryIds.Length > 0)
        {
            categories = categories.Where(c => request.CategoryIds.Contains(c.CategoryId)).ToList();
        }

        var totalCount = categories.Count;
        
        if (request.PageNumber.HasValue && request.PageSize.HasValue)
        {
            categories = categories.Skip((request.PageNumber.Value - 1) * request.PageSize.Value)
                .Take(request.PageSize.Value).ToList();
        }
        
        return new Pagination<TopProductsByCategoryResponse>
        {
            Items = categories,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}
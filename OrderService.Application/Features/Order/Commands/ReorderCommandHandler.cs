using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Application.DTOs.Response;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Application.Interfaces.External;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;

namespace OrderService.Application.Features.Order.Commands;

public record ReorderCommand(long Id) : IRequest<CartResponse>;

public class ReorderCommandHandler : IRequestHandler<ReorderCommand, CartResponse>
{
    private readonly IOrderServiceDbContext _dbContext;
    private readonly ILogger<ReorderCommandHandler> _logger;
    private readonly IHttpContextAccessor _accessor;
    private readonly IProductApi _productApi;

    public ReorderCommandHandler(
        IOrderServiceDbContext dbContext,
        ILogger<ReorderCommandHandler> logger,
        IHttpContextAccessor accessor,
        IProductApi productApi
    )
    {
        _dbContext = dbContext;
        _logger = logger;
        _accessor = accessor;
        _productApi = productApi;
    }
    public async Task<CartResponse> Handle(ReorderCommand request, CancellationToken cancellationToken)
    {
        var customerIdStr = _accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdStr == null)
        {
            _logger.LogWarning("User is not Authorized");
            throw new NotAuthorizedException();
        }

        long.TryParse(customerIdStr, out var customerId);

        var order = await _dbContext.Orders.Include(o=>o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == request.Id && o.CustomerId == customerId, cancellationToken);
        
        if (order == null)
        {
            _logger.LogWarning("Order with Id {Id} not found", request.Id);
            throw new OrderNotFoundException();
        }

        if (order.Status != OrderStatus.CancelledByCustomer &&
            order.Status != OrderStatus.CancelledByMarket &&
            order.Status != OrderStatus.Completed)
        {
            _logger.LogWarning("Customer {Id} cannot reorder not completed and not cancelled orders", customerId);
            throw new IncorrectOperationException("You cannot reorder not completed and not cancelled orders");
        }

        var cartExists = await _dbContext.Carts.AnyAsync(c => c.CustomerId == customerId, cancellationToken);
        
        if (cartExists)
        {
            _logger.LogWarning("Cart already exists for customer {id}", customerId);
            throw new CartAlreadyExistsException();
        }

        var productIds = order.OrderItems.Select(o => o.ProductId).ToArray();

        var getProductByIds = new IProductApi.GetProductsByIdsRequest
        {
            ProductIds = productIds,
            MarketId = order.MarketId
        };

        var token = _accessor.HttpContext?.Request.Headers["Authorization"].ToString();

        if (token == null)
        {
            throw new NotAuthorizedException();
        }

        var products = await _productApi.GetProductByIds(getProductByIds, token);

        foreach (var item in order.OrderItems)
        {
            var product = products.FirstOrDefault(p => p.Id == item.ProductId);

            if (product == null)
            {
                _logger.LogWarning("Product not found");
                throw new ProductNotFoundException();
            }

            if (item.Quantity > product.Stock)
            {
                _logger.LogWarning("Insufficient stock for product {id}", product.Id);
                throw new InsufficientStockException(product.Id);
            }
        }

        var cart = new CartEntity
        {
            CustomerId = customerId,
            MarketId = order.MarketId,
            CreatedAt = DateTime.UtcNow
        };

        var cartItems = new List<CartItemsEntity>();

        foreach (var item in order.OrderItems)
        {
            var cartItem = new CartItemsEntity
            {
                CartId = cart.Id,
                ProductId = item.ProductId,
                MarketId = item.MarketId,
                Price = item.Price,
                Quantity = item.Quantity,
                TotalItemPrice = item.Quantity * item.Price
            };
            cartItems.Add(cartItem);
        }

        cart.CartItems = cartItems;
        cart.TotalPrice = order.TotalPrice;

        _logger.LogInformation("Cart is created successfully for customer {id}", customerId);
        await _dbContext.Carts.AddAsync(cart, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CartResponse
        {
            Id = cart.Id,
            CustomerId = cart.CustomerId,
            CartItems = cart.CartItems.Select(ci => new CartItemsResponse
            {
                Id = ci.Id,
                CartId = ci.CartId,
                ProductId = ci.ProductId,
                Price = ci.Price,
                Quantity = ci.Quantity,
                MarketId = ci.MarketId,
                TotalItemPrice = ci.TotalItemPrice
            }).ToList(),
            TotalPrice = cart.TotalPrice
        };
    }
}
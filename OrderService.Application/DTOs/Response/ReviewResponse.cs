using OrderService.Domain.Enums;

namespace OrderService.Application.DTOs.Response;

public class ReviewResponse
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public long ProductId { get; set; }
    public long MarketId { get; set; }
    public long CustomerId { get; set; }
    public ProductRate Rate { get; set; }
    public string? Message { get; set; }
    public DateTime CreatedAt { get; set; }
}
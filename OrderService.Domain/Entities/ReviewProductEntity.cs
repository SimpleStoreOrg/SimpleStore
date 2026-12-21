using OrderService.Domain.Enums;

namespace OrderService.Domain.Entities;

public class ReviewProductEntity : BaseEntity
{
    public long OrderId { get; set; }
    public long ProductId { get; set; }
    public long MarketId { get; set; }
    public long CustomerId { get; set; }
    public ProductRate Rate { get; set; }
    public string? Message { get; set; }
}
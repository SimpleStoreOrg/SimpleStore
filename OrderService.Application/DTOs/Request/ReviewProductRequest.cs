using OrderService.Domain.Enums;

namespace OrderService.Application.DTOs.Request;

public class ReviewProductRequest
{
    public long ProductId { get; set; }
    public ProductRate Rate { get; set; }
    public string? Message { get; set; }
}
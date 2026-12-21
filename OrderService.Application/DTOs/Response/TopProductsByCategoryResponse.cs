namespace OrderService.Application.DTOs.Response;

public class TopProductsByCategoryResponse
{
    public long CategoryId { get; set; }
    public List<TopProductsResponse> Products { get; set; }
}

public class TopProductsResponse
{
    public long ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal Price { get; set; }
    public decimal SoldQuantity { get; set; }
}
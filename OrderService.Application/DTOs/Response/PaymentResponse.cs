namespace OrderService.Application.DTOs.Response;

public class PaymentResponse
{
    public long Id { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Change { get; set; }
}
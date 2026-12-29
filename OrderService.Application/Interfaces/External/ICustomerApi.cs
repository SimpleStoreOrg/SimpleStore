using Refit;

namespace OrderService.Application.Interfaces.External;

public interface ICustomerApi
{
    [Get("/api/Customer/{id}")]
    Task<CustomerResponse> GetCustomerByIdAsync(long id, [Header("Authorization")] string token);
}

public class CustomerResponse
{
    public long Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
}
using Microsoft.AspNetCore.Http;
using OrderService.Application.Exceptions;
using OrderService.Application.Interfaces;
using OrderService.Application.Interfaces.External;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;

namespace OrderService.Application.Services;

public class OrderNotificationService
{
    private readonly IEmailSender _emailSender;
    private readonly IHttpContextAccessor _accessor;
    private readonly ICustomerApi _customerApi;

    public OrderNotificationService(
        IEmailSender emailSender,
        IHttpContextAccessor accessor,
        ICustomerApi customerApi)
    {
        _emailSender = emailSender;
        _accessor = accessor;
        _customerApi = customerApi;
    }

    public async Task NotifyOrderStatusAsync(OrderEntity order)
    {
        var token = _accessor.HttpContext?.Request.Headers["Authorization"].ToString();
        if (token == null)
        {
            throw new NotAuthorizedException();
        }

        var customer = await _customerApi.GetCustomerByIdAsync(order.CustomerId, token);
        string subject = "";
        string body = "";
        
        if (order.Status == OrderStatus.Accepted)
        {
            subject = $"Order #{order.Id} Accepted";
            body = $"<p>Hi {customer.Name} your order has been accepted by the market</p>";
        }
        else if (order.Status == OrderStatus.Collecting)
        {
            subject = $"Order #{order.Id} is Being Collected";
            body = $"<p>Hi {customer.Name} we are collecting your items</p>";
        }
        else if (order.Status == OrderStatus.ReadyToGo)
        {
            subject = $"Order #{order.Id} is Ready to Go";
            body = $"<p>Hi {customer.Name} your order is ready to go</p>";
        }
        else if (order.Status == OrderStatus.Completed)
        {
            subject = $"Order #{order.Id} Completed";
            body = $"<p>Hi {customer.Name} your order is completed. Thank you</p>";
        }
        else if (order.Status == OrderStatus.UnAssigned)
        {
            subject = $"Order #{order.Id} Status Update";
            body = $"<p>Hi {customer.Name} your order is unassigned and waiting for a new shopper assistant</p>";
        }
        else if (order.Status == OrderStatus.CancelledByCustomer)
        {
            subject = $"Order #{order.Id} Cancelled";
            body = $"<p>Hi {customer.Name} your order has been cancelled</p>";
        }
        else if (order.Status == OrderStatus.CancelledByMarket)
        {
            subject = $"Order #{order.Id} Cancelled by Market";
            body = $"<p>Hi {customer.Name} unfortunately your order was cancelled by the market</p>";
        }
        
        await _emailSender.SendEmailAsync(customer.Email, subject, body);
    }
}
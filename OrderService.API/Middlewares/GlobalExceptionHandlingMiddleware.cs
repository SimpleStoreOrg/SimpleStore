using Microsoft.AspNetCore.Mvc;
using OrderService.Application.Exceptions;

namespace OrderService.API.Middlewares;

public class GlobalExceptionHandlingMiddleware : IMiddleware
{
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

    public GlobalExceptionHandlingMiddleware(ILogger<GlobalExceptionHandlingMiddleware> logger)
    {
        _logger = logger;
    }
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception e)
        {
            _logger.LogError(e, e.Message);
            
            context.Response.ContentType = "application/json";

            if (e is BaseException exception)
            {
                context.Response.StatusCode = exception.StatusCode;

                ProblemDetails problem = new ProblemDetails
                {
                    Status = exception.StatusCode,
                    Title = "Server Error",
                    Detail = exception.Message,
                    Instance = context.Request.Path
                };

                await context.Response.WriteAsJsonAsync(problem);
            }
            else
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;

                ProblemDetails problem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Type = "Server error",
                    Detail = "An internal server error has occured",
                    Instance = context.Request.Path
                };

                await context.Response.WriteAsJsonAsync(problem);
            }
        }
    }
}
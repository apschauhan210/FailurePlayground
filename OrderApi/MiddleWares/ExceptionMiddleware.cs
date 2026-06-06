using System.Text.Json;
using OrderApi.Exceptions;

namespace OrderApi.Middlewares;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleException(context, ex);
        }
    }

    private async Task HandleException(HttpContext context, Exception ex)
    {
        context.Response.ContentType = "application/json";

        switch (ex)
        {
            case PaymentGatewayTimeoutException: context.Response.StatusCode = 504;
                                            break;

            case OrderNotFoundException: context.Response.StatusCode = 404;
                                            break;
            case InvalidStatusTransitionException: context.Response.StatusCode = 400;
                                                    break;
            case PaymentGatewayException: context.Response.StatusCode = 409;
                                            break;

            default: context.Response.StatusCode = 500;
                        break;
        }

        await context.Response.WriteAsJsonAsync(
            new
            {
                error = ex.GetType().Name,
                message = ex.Message,
                // innerException = ex?.InnerException?.Data
            }
        );
    }
}
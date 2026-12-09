using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Exceptions;

public class ApiExceptionHandlerMiddleware(RequestDelegate next, ILogger<ApiExceptionHandlerMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex) when (context.Response.HasStarted)
        {
            logger.LogError(ex, "Exception after the response started");
            throw;
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client went away, so there is no one to answer.
        }
        catch (ApiException ex)
        {
            logger.LogWarning(ex, "API Error: {Message}", ex.Message);
            await WriteError(context, ex.StatusCode, ex.Message);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            logger.LogWarning(ex, "Unique violation");
            await WriteError(context, 409, "This already exists");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception");
            await WriteError(context, 500, "Internal server error");
        }
    }

    private static Task WriteError(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsync(JsonSerializer.Serialize(new { error = message }));
    }
}

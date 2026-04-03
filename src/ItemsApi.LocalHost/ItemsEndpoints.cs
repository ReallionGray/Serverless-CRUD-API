using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ItemsApi;

namespace ItemsApi.LocalHost.Endpoints;

internal static class ItemsEndpoints
{
    public static IEndpointRouteBuilder MapItemsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/items", CreateItem).WithName("CreateItem");
        app.MapGet("/items/{itemId}", GetItem).WithName("GetItem");
        app.MapPut("/items/{itemId}", UpdateItem).WithName("UpdateItem");
        app.MapDelete("/items/{itemId}", DeleteItem).WithName("DeleteItem");
        return app;
    }

    private static async Task<IResult> CreateItem(CreateItemRequest request, ItemRepository repository, ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger("CreateItem");
        try
        {
            ItemValidation.ValidateUpsertRequest(request.Name, request.Description);

            var item = new ItemRecord(
                Guid.NewGuid().ToString(),
                request.Name.Trim(),
                request.Description.Trim(),
                DateTimeOffset.UtcNow.ToString("O"));

            await repository.CreateAsync(item);
            logger.LogInformation("Created item {ItemId}", item.ItemId);
            return Results.Created($"/items/{item.ItemId}", item);
        }
        catch (InputValidationException ex)
        {
            logger.LogWarning(ex, "Validation failed");
            return Results.BadRequest(new ErrorResponse(ex.Message, Guid.NewGuid().ToString()));
        }
        catch (HttpRequestException)
        {
            return Results.BadRequest(new ErrorResponse("A downstream service is unavailable.", Guid.NewGuid().ToString()));
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, instance: Guid.NewGuid().ToString(), statusCode: 500, title: "An unexpected error occurred.");
        }
    }

    private static async Task<IResult> GetItem(string itemId, ItemRepository repository, ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger("GetItem");
        try
        {
            ItemValidation.ValidateItemId(itemId);
            var item = await repository.GetAsync(itemId);

            return item is null
                ? Results.NotFound(new ErrorResponse($"Item '{itemId}' was not found.", Guid.NewGuid().ToString()))
                : Results.Ok(item);
        }
        catch (InputValidationException ex)
        {
            logger.LogWarning(ex, "Validation failed");
            return Results.BadRequest(new ErrorResponse(ex.Message, Guid.NewGuid().ToString()));
        }
        catch (HttpRequestException)
        {
            return Results.BadRequest(new ErrorResponse("A downstream service is unavailable.", Guid.NewGuid().ToString()));
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, instance: Guid.NewGuid().ToString(), statusCode: 500, title: "An unexpected error occurred.");
        }
    }

    private static async Task<IResult> UpdateItem(string itemId, UpdateItemRequest request, ItemRepository repository, ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger("UpdateItem");
        try
        {
            ItemValidation.ValidateItemId(itemId);
            ItemValidation.ValidateUpsertRequest(request.Name, request.Description);

            var updated = await repository.UpdateAsync(itemId, request.Name.Trim(), request.Description.Trim());
            return updated is null
                ? Results.NotFound(new ErrorResponse($"Item '{itemId}' was not found.", Guid.NewGuid().ToString()))
                : Results.Ok(updated);
        }
        catch (InputValidationException ex)
        {
            logger.LogWarning(ex, "Validation failed");
            return Results.BadRequest(new ErrorResponse(ex.Message, Guid.NewGuid().ToString()));
        }
        catch (HttpRequestException)
        {
            return Results.BadRequest(new ErrorResponse("A downstream service is unavailable.", Guid.NewGuid().ToString()));
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, instance: Guid.NewGuid().ToString(), statusCode: 500, title: "An unexpected error occurred.");
        }
    }

    private static async Task<IResult> DeleteItem(string itemId, ItemRepository repository, ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger("DeleteItem");
        try
        {
            ItemValidation.ValidateItemId(itemId);
            var deleted = await repository.DeleteAsync(itemId);
            return deleted
                ? Results.NoContent()
                : Results.NotFound(new ErrorResponse($"Item '{itemId}' was not found.", Guid.NewGuid().ToString()));
        }
        catch (InputValidationException ex)
        {
            logger.LogWarning(ex, "Validation failed");
            return Results.BadRequest(new ErrorResponse(ex.Message, Guid.NewGuid().ToString()));
        }
        catch (HttpRequestException)
        {
            return Results.BadRequest(new ErrorResponse("A downstream service is unavailable.", Guid.NewGuid().ToString()));
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, instance: Guid.NewGuid().ToString(), statusCode: 500, title: "An unexpected error occurred.");
        }
    }
}
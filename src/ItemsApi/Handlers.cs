using System.Net;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;

namespace ItemsApi;

public sealed class CreateItemFunction : LambdaFunctionBase
{
    public CreateItemFunction()
    {
    }

    internal CreateItemFunction(ItemRepository repository) : base(repository)
    {
    }

    public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        return await ExecuteAsync(request, context, async requestId =>
        {
            var createRequest = DeserializeBody<CreateItemRequest>(request.Body);
            ValidateUpsertRequest(createRequest.Name, createRequest.Description);

            var item = new ItemRecord(
                Guid.NewGuid().ToString(),
                createRequest.Name.Trim(),
                createRequest.Description.Trim(),
                DateTimeOffset.UtcNow.ToString("O"));

            await Repository.CreateAsync(item);
            return CreateResponse(HttpStatusCode.Created, item);
        });
    }
}

public sealed class GetItemFunction : LambdaFunctionBase
{
    public GetItemFunction()
    {
    }

    internal GetItemFunction(ItemRepository repository) : base(repository)
    {
    }

    public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        return await ExecuteAsync(request, context, async requestId =>
        {
            var itemId = GetRequiredItemId(request);
            var item = await Repository.GetAsync(itemId);

            return item is null
                ? CreateResponse(HttpStatusCode.NotFound, new ErrorResponse($"Item '{itemId}' was not found.", requestId))
                : CreateResponse(HttpStatusCode.OK, item);
        });
    }
}

public sealed class UpdateItemFunction : LambdaFunctionBase
{
    public UpdateItemFunction()
    {
    }

    internal UpdateItemFunction(ItemRepository repository) : base(repository)
    {
    }

    public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        return await ExecuteAsync(request, context, async requestId =>
        {
            var itemId = GetRequiredItemId(request);
            var updateRequest = DeserializeBody<UpdateItemRequest>(request.Body);
            ValidateUpsertRequest(updateRequest.Name, updateRequest.Description);

            var updated = await Repository.UpdateAsync(itemId, updateRequest.Name.Trim(), updateRequest.Description.Trim());
            return updated is null
                ? CreateResponse(HttpStatusCode.NotFound, new ErrorResponse($"Item '{itemId}' was not found.", requestId))
                : CreateResponse(HttpStatusCode.OK, updated);
        });
    }
}

public sealed class DeleteItemFunction : LambdaFunctionBase
{
    public DeleteItemFunction()
    {
    }

    internal DeleteItemFunction(ItemRepository repository) : base(repository)
    {
    }

    public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        return await ExecuteAsync(request, context, async requestId =>
        {
            var itemId = GetRequiredItemId(request);
            var deleted = await Repository.DeleteAsync(itemId);

            return deleted
                ? new APIGatewayProxyResponse { StatusCode = (int)HttpStatusCode.NoContent, Headers = DefaultHeaders() }
                : CreateResponse(HttpStatusCode.NotFound, new ErrorResponse($"Item '{itemId}' was not found.", requestId));
        });
    }
}

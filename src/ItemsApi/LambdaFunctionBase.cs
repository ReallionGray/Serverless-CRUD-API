using System.Net;
using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;

namespace ItemsApi;

public abstract class LambdaFunctionBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    protected ItemRepository Repository { get; }

    protected LambdaFunctionBase()
        : this(new ItemRepository(new AmazonDynamoDBClient(), GetRequiredEnvironmentVariable("ITEMS_TABLE_NAME")))
    {
    }

    protected LambdaFunctionBase(ItemRepository repository)
    {
        Repository = repository;
    }

    protected async Task<APIGatewayProxyResponse> ExecuteAsync(
        APIGatewayProxyRequest request,
        ILambdaContext context,
        Func<string, Task<APIGatewayProxyResponse>> operation)
    {
        var requestId = context.AwsRequestId;

        try
        {
            Log("request_received", new
            {
                requestId,
                method = request.HttpMethod,
                path = request.Path,
                resource = request.Resource
            });

            var response = await operation(requestId);

            Log("request_completed", new
            {
                requestId,
                statusCode = response.StatusCode,
                method = request.HttpMethod,
                path = request.Path
            });

            return response;
        }
        catch (InputValidationException ex)
        {
            Log("validation_failed", new { requestId, error = ex.Message });
            return CreateResponse(HttpStatusCode.BadRequest, new ErrorResponse(ex.Message, requestId));
        }
        catch (HttpRequestException ex)
        {
            Log("configuration_error", new { requestId, error = ex.Message });
            return CreateResponse(HttpStatusCode.InternalServerError, new ErrorResponse("A downstream service is unavailable.", requestId));
        }
        catch (Exception ex)
        {
            Log("unhandled_error", new
            {
                requestId,
                error = ex.Message,
                exceptionType = ex.GetType().FullName
            });

            return CreateResponse(HttpStatusCode.InternalServerError, new ErrorResponse("An unexpected error occurred.", requestId));
        }
    }

    protected static T DeserializeBody<T>(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new InputValidationException("Request body is required.");
        }

        try
        {
            var value = JsonSerializer.Deserialize<T>(body, JsonOptions);
            return value is null
                ? throw new InputValidationException("Request body is invalid.")
                : value;
        }
        catch (JsonException)
        {
            throw new InputValidationException("Request body must be valid JSON.");
        }
    }

    protected static string GetRequiredItemId(APIGatewayProxyRequest request)
    {
        request.PathParameters ??= new Dictionary<string, string>();
        var itemId = request.PathParameters.TryGetValue("itemId", out var value) ? value : null;
        ItemValidation.ValidateItemId(itemId);
        return itemId!;
    }

    protected static void ValidateUpsertRequest(string? name, string? description)
    {
        ItemValidation.ValidateUpsertRequest(name, description);
    }

    protected static APIGatewayProxyResponse CreateResponse(HttpStatusCode statusCode, object body)
    {
        return new APIGatewayProxyResponse
        {
            StatusCode = (int)statusCode,
            Headers = DefaultHeaders(),
            Body = JsonSerializer.Serialize(body, JsonOptions)
        };
    }

    protected static APIGatewayProxyResponse CreateTextResponse(HttpStatusCode statusCode, string body, string contentType)
    {
        return new APIGatewayProxyResponse
        {
            StatusCode = (int)statusCode,
            Headers = DefaultHeaders(contentType),
            Body = body
        };
    }

    protected static Dictionary<string, string> DefaultHeaders() => DefaultHeaders("application/json");

    protected static Dictionary<string, string> DefaultHeaders(string contentType) => new()
    {
        ["Content-Type"] = contentType
    };

    private static void Log(string message, object payload)
    {
        LambdaLogger.Log($"{JsonSerializer.Serialize(new { message, payload }, JsonOptions)}{Environment.NewLine}");
    }

    private static string GetRequiredEnvironmentVariable(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException($"Environment variable '{name}' is required.")
            : value;
    }
}

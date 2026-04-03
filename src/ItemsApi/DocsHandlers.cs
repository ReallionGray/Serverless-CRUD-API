using System.Net;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;

namespace ItemsApi;

public sealed class OpenApiFunction : LambdaFunctionBase
{
    public OpenApiFunction()
    {
    }

    internal OpenApiFunction(ItemRepository repository) : base(repository)
    {
    }

    public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        return await ExecuteAsync(request, context, requestId =>
        {
            var document = OpenApiDocumentFactory.Create(request, requestId);
            return Task.FromResult(CreateResponse(HttpStatusCode.OK, document));
        });
    }
}

public sealed class SwaggerUiFunction : LambdaFunctionBase
{
    public SwaggerUiFunction()
    {
    }

    internal SwaggerUiFunction(ItemRepository repository) : base(repository)
    {
    }

    public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        return await ExecuteAsync(request, context, _ =>
        {
            const string html = """
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>Items API Swagger UI</title>
  <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css" />
  <style>
    html { box-sizing: border-box; overflow-y: scroll; }
    *, *:before, *:after { box-sizing: inherit; }
    body { margin: 0; background: #f5f7fb; }
  </style>
</head>
<body>
  <div id="swagger-ui"></div>
  <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
  <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-standalone-preset.js"></script>
  <script>
    window.onload = function () {
      const openApiUrl = new URL('openapi.json', window.location.href).toString();
      window.ui = SwaggerUIBundle({
        url: openApiUrl,
        dom_id: '#swagger-ui',
        presets: [
          SwaggerUIBundle.presets.apis,
          SwaggerUIStandalonePreset
        ],
        layout: 'StandaloneLayout'
      });
    };
  </script>
</body>
</html>
""";

            return Task.FromResult(CreateTextResponse(HttpStatusCode.OK, html, "text/html; charset=utf-8"));
        });
    }
}

internal static class OpenApiDocumentFactory
{
    public static object Create(APIGatewayProxyRequest request, string requestId)
    {
        var serverUrl = BuildServerUrl(request);

        return new
        {
            openapi = "3.0.3",
            info = new
            {
                title = "Items API",
                version = "1.0.0",
                description = "Serverless CRUD API for managing items in DynamoDB."
            },
            servers = new[]
            {
                new { url = serverUrl }
            },
            paths = new Dictionary<string, object>
            {
                ["/items"] = new
                {
                    post = new
                    {
                        summary = "Create a new item",
                        operationId = "createItem",
                        requestBody = new
                        {
                            required = true,
                            content = new Dictionary<string, object>
                            {
                                ["application/json"] = new
                                {
                                    schema = new Dictionary<string, string>
                                    {
                                        ["$ref"] = "#/components/schemas/UpsertItemRequest"
                                    }
                                }
                            }
                        },
                        responses = new Dictionary<string, object>
                        {
                            ["201"] = new
                            {
                                description = "Item created",
                                content = JsonContent("#/components/schemas/Item")
                            },
                            ["400"] = ErrorResponse("Invalid request payload")
                        }
                    }
                },
                ["/items/{itemId}"] = new
                {
                    get = new
                    {
                        summary = "Retrieve an item by ID",
                        operationId = "getItem",
                        parameters = new[] { ItemIdParameter() },
                        responses = new Dictionary<string, object>
                        {
                            ["200"] = new
                            {
                                description = "Item found",
                                content = JsonContent("#/components/schemas/Item")
                            },
                            ["404"] = ErrorResponse("Item not found")
                        }
                    },
                    put = new
                    {
                        summary = "Update an existing item",
                        operationId = "updateItem",
                        parameters = new[] { ItemIdParameter() },
                        requestBody = new
                        {
                            required = true,
                            content = new Dictionary<string, object>
                            {
                                ["application/json"] = new
                                {
                                    schema = new Dictionary<string, string>
                                    {
                                        ["$ref"] = "#/components/schemas/UpsertItemRequest"
                                    }
                                }
                            }
                        },
                        responses = new Dictionary<string, object>
                        {
                            ["200"] = new
                            {
                                description = "Item updated",
                                content = JsonContent("#/components/schemas/Item")
                            },
                            ["400"] = ErrorResponse("Invalid request payload"),
                            ["404"] = ErrorResponse("Item not found")
                        }
                    },
                    delete = new
                    {
                        summary = "Delete an item by ID",
                        operationId = "deleteItem",
                        parameters = new[] { ItemIdParameter() },
                        responses = new Dictionary<string, object>
                        {
                            ["204"] = new { description = "Item deleted" },
                            ["404"] = ErrorResponse("Item not found")
                        }
                    }
                },
                ["/openapi.json"] = new
                {
                    get = new
                    {
                        summary = "Retrieve the OpenAPI specification",
                        operationId = "getOpenApiDocument",
                        responses = new Dictionary<string, object>
                        {
                            ["200"] = new
                            {
                                description = "OpenAPI document",
                                content = JsonContent()
                            }
                        }
                    }
                },
                ["/swagger"] = new
                {
                    get = new
                    {
                        summary = "Open Swagger UI",
                        operationId = "getSwaggerUi",
                        responses = new Dictionary<string, object>
                        {
                            ["200"] = new
                            {
                                description = "Swagger UI HTML page",
                                content = new Dictionary<string, object>
                                {
                                    ["text/html"] = new
                                    {
                                        schema = new
                                        {
                                            type = "string"
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            },
            components = new
            {
                schemas = new Dictionary<string, object>
                {
                    ["UpsertItemRequest"] = new
                    {
                        type = "object",
                        required = new[] { "name", "description" },
                        properties = new
                        {
                            name = new
                            {
                                type = "string",
                                maxLength = 200
                            },
                            description = new
                            {
                                type = "string",
                                maxLength = 2000
                            }
                        }
                    },
                    ["Item"] = new
                    {
                        type = "object",
                        required = new[] { "itemId", "name", "description", "createdAt" },
                        properties = new
                        {
                            itemId = new { type = "string", format = "uuid" },
                            name = new { type = "string" },
                            description = new { type = "string" },
                            createdAt = new { type = "string", format = "date-time" }
                        }
                    },
                    ["ErrorResponse"] = new
                    {
                        type = "object",
                        required = new[] { "message", "requestId" },
                        properties = new
                        {
                            message = new { type = "string" },
                            requestId = new { type = "string", example = requestId }
                        }
                    }
                }
            }
        };
    }

    private static object ItemIdParameter() => new
    {
        name = "itemId",
        @in = "path",
        required = true,
        schema = new
        {
            type = "string"
        }
    };

    private static object ErrorResponse(string description) => new
    {
        description,
        content = JsonContent("#/components/schemas/ErrorResponse")
    };

    private static Dictionary<string, object> JsonContent(string? schemaRef = null)
    {
        object schema = schemaRef is null
            ? new { type = "object" }
            : new Dictionary<string, string> { ["$ref"] = schemaRef };

        return new Dictionary<string, object>
        {
            ["application/json"] = new
            {
                schema
            }
        };
    }

    private static string BuildServerUrl(APIGatewayProxyRequest request)
    {
        var proto = request.Headers?.TryGetValue("X-Forwarded-Proto", out var forwardedProto) == true
            ? forwardedProto
            : "https";
        var host = request.Headers?.TryGetValue("Host", out var forwardedHost) == true
            ? forwardedHost
            : "localhost";
        var stage = request.RequestContext?.Stage;

        return string.IsNullOrWhiteSpace(stage)
            ? $"{proto}://{host}"
            : $"{proto}://{host}/{stage}";
    }
}

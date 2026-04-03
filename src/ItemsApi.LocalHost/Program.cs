using Amazon;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using ItemsApi;
using ItemsApi.LocalHost.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<IAmazonDynamoDB>(_ =>
{
    var serviceUrl = builder.Configuration["DYNAMODB_SERVICE_URL"];
    var regionName = builder.Configuration["AWS_REGION"] ?? builder.Configuration["AWS__Region"];

    if (!string.IsNullOrWhiteSpace(serviceUrl))
    {
        var localConfig = new AmazonDynamoDBConfig
        {
            ServiceURL = serviceUrl
        };

        if (!string.IsNullOrWhiteSpace(regionName))
        {
            localConfig.AuthenticationRegion = regionName;
        }

        return new AmazonDynamoDBClient(
            new BasicAWSCredentials(
                builder.Configuration["AWS_ACCESS_KEY_ID"] ?? "local",
                builder.Configuration["AWS_SECRET_ACCESS_KEY"] ?? "local"),
            localConfig);
    }

    var config = new AmazonDynamoDBConfig
    {
        RegionEndpoint = RegionEndpoint.GetBySystemName(regionName ?? RegionEndpoint.USEast1.SystemName)
    };

    return new AmazonDynamoDBClient(config);
});
builder.Services.AddSingleton<ItemRepository>(serviceProvider =>
{
    var tableName = builder.Configuration["ITEMS_TABLE_NAME"];
    if (string.IsNullOrWhiteSpace(tableName))
    {
        throw new InvalidOperationException("Configuration key 'ITEMS_TABLE_NAME' is required.");
    }

    return new ItemRepository(serviceProvider.GetRequiredService<IAmazonDynamoDB>(), tableName);
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapItemsEndpoints();

app.Run();

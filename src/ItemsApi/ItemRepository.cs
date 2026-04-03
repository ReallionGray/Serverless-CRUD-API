using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;

namespace ItemsApi;

public sealed class ItemRepository
{
    private readonly IAmazonDynamoDB dynamoDb;
    private readonly string tableName;

    public ItemRepository(IAmazonDynamoDB dynamoDb, string tableName)
    {
        this.dynamoDb = dynamoDb;
        this.tableName = tableName;
    }

    public async Task CreateAsync(ItemRecord item)
    {
        var request = new PutItemRequest
        {
            TableName = tableName,
            Item = ToAttributes(item),
            ConditionExpression = "attribute_not_exists(itemId)"
        };

        await dynamoDb.PutItemAsync(request);
    }

    public async Task<ItemRecord?> GetAsync(string itemId)
    {
        var response = await dynamoDb.GetItemAsync(new GetItemRequest
        {
            TableName = tableName,
            Key = new Dictionary<string, AttributeValue>
            {
                ["itemId"] = new() { S = itemId }
            },
            ConsistentRead = true
        });

        return response.IsItemSet ? FromAttributes(response.Item) : null;
    }

    public async Task<ItemRecord?> UpdateAsync(string itemId, string name, string description)
    {
        try
        {
            var response = await dynamoDb.UpdateItemAsync(new Amazon.DynamoDBv2.Model.UpdateItemRequest
            {
                TableName = tableName,
                Key = new Dictionary<string, AttributeValue>
                {
                    ["itemId"] = new() { S = itemId }
                },
                UpdateExpression = "SET #name = :name, #description = :description",
                ConditionExpression = "attribute_exists(itemId)",
                ExpressionAttributeNames = new Dictionary<string, string>
                {
                    ["#name"] = "name",
                    ["#description"] = "description"
                },
                ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                {
                    [":name"] = new() { S = name },
                    [":description"] = new() { S = description }
                },
                ReturnValues = ReturnValue.ALL_NEW
            });

            return response.Attributes.Count == 0 ? null : FromAttributes(response.Attributes);
        }
        catch (ConditionalCheckFailedException)
        {
            return null;
        }
    }

    public async Task<bool> DeleteAsync(string itemId)
    {
        try
        {
            await dynamoDb.DeleteItemAsync(new DeleteItemRequest
            {
                TableName = tableName,
                Key = new Dictionary<string, AttributeValue>
                {
                    ["itemId"] = new() { S = itemId }
                },
                ConditionExpression = "attribute_exists(itemId)"
            });

            return true;
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }
    }

    private static Dictionary<string, AttributeValue> ToAttributes(ItemRecord item) => new()
    {
        ["itemId"] = new() { S = item.ItemId },
        ["name"] = new() { S = item.Name },
        ["description"] = new() { S = item.Description },
        ["createdAt"] = new() { S = item.CreatedAt }
    };

    private static ItemRecord FromAttributes(Dictionary<string, AttributeValue> attributes) =>
        new(
            attributes["itemId"].S,
            attributes["name"].S,
            attributes["description"].S,
            attributes["createdAt"].S);
}

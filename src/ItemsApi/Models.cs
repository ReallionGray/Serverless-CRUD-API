namespace ItemsApi;

public sealed record CreateItemRequest(string Name, string Description);

public sealed record UpdateItemRequest(string Name, string Description);

public sealed record ItemRecord(string ItemId, string Name, string Description, string CreatedAt);

public sealed record ErrorResponse(string Message, string RequestId);

public sealed class InputValidationException : Exception
{
    public InputValidationException(string message) : base(message)
    {
    }
}

namespace ItemsApi;

public static class ItemValidation
{
    public static void ValidateItemId(string? itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            throw new InputValidationException("Path parameter 'itemId' is required.");
        }
    }

    public static void ValidateUpsertRequest(string? name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InputValidationException("Field 'name' is required.");
        }

        if (name.Trim().Length > 200)
        {
            throw new InputValidationException("Field 'name' must be 200 characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new InputValidationException("Field 'description' is required.");
        }

        if (description.Trim().Length > 2000)
        {
            throw new InputValidationException("Field 'description' must be 2000 characters or fewer.");
        }
    }
}

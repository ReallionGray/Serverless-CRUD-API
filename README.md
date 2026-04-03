# Serverless CRUD API

Production-ready CRUD API built with AWS Lambda (.NET 8), API Gateway, and DynamoDB.

## Architecture

- Four Lambda functions, one for each CRUD operation
- Additional Lambda functions expose the OpenAPI document and Swagger UI
- API Gateway REST API fronting the Lambda functions
- DynamoDB table named `Items` using `itemId` as the partition key
- Structured JSON logging through `LambdaLogger`
- Configuration via environment variables

## Project Structure

```text
.
|-- src/ItemsApi
|   |-- Handlers.cs
|   |-- DocsHandlers.cs
|   |-- LambdaFunctionBase.cs
|   |-- ItemRepository.cs
|   |-- Models.cs
|   `-- ItemsApi.Lambda.csproj
`-- template.yaml
```

## Data Model

Each item stored in DynamoDB contains:

- `itemId` string, primary key
- `name` string
- `description` string
- `createdAt` ISO-8601 UTC timestamp

## API Endpoints

### `POST /items`

Creates an item. The function validates `name` and `description`, generates a UUID for `itemId`, and sets `createdAt`.

Request body:

```json
{
  "name": "Example item",
  "description": "Example description"
}
```

Returns:

- `201 Created` with the created item
- `400 Bad Request` for invalid input

### `GET /items/{itemId}`

Retrieves a single item by ID.

Returns:

- `200 OK` with the item
- `404 Not Found` if the item does not exist

### `PUT /items/{itemId}`

Updates `name` and `description` for an existing item.

Request body:

```json
{
  "name": "Updated item",
  "description": "Updated description"
}
```

Returns:

- `200 OK` with the updated item
- `400 Bad Request` for invalid input
- `404 Not Found` if the item does not exist

### `DELETE /items/{itemId}`

Deletes an existing item.

Returns:

- `204 No Content` when deletion succeeds
- `404 Not Found` if the item does not exist

### `GET /openapi.json`

Returns the OpenAPI 3.0 document for the deployed API.

### `GET /swagger`

Serves Swagger UI for interactive exploration and testing of the API.

## Environment Variables

- `ITEMS_TABLE_NAME`: DynamoDB table name. Set automatically by SAM during deployment.

## Deployment Prerequisites

- .NET 8 SDK
- AWS SAM CLI
- AWS credentials configured for the target account and region

## Build

```bash
dotnet restore src/ItemsApi/ItemsApi.Lambda.csproj
dotnet build src/ItemsApi/ItemsApi.Lambda.csproj --configuration Release
```

For the local Swagger host:

```bash
dotnet restore src/ItemsApi.LocalHost/ItemsApi.LocalHost.csproj
dotnet run --project src/ItemsApi.LocalHost/ItemsApi.LocalHost.csproj
```

Run tests:

```bash
dotnet restore test/ItemsApi.Tests/ItemsApi.Tests.csproj
dotnet test test/ItemsApi.Tests/ItemsApi.Tests.csproj --configuration Debug
```

## Deploy with SAM

1. Build the serverless application:

```bash
sam build
```

2. Deploy it:

```bash
sam deploy --guided
```

Recommended guided answers:

- Stack Name: `serverless-crud-api`
- AWS Region: your target region
- Confirm changes before deploy: `Y`
- Allow SAM CLI IAM role creation: `Y`
- Save arguments to configuration file: `Y`

After the first deployment, subsequent deploys can use:

```bash
sam build
sam deploy
```

## Swagger UI

Local Swagger UI:

```text
http://localhost:5071/swagger
```

After deployment:

```bash
open "https://<api-id>.execute-api.<region>.amazonaws.com/Prod/swagger"
```

Or browse to:

```text
https://<api-id>.execute-api.<region>.amazonaws.com/Prod/swagger
```

The OpenAPI JSON is available at:

```text
https://<api-id>.execute-api.<region>.amazonaws.com/Prod/openapi.json
```

## Assumptions

- The `Items` table uses `itemId` as its only key and does not require secondary indexes.
- `name` and `description` are mandatory for create and update operations.
- `createdAt` is added as an operational field even though the base requirement only mandates `itemId`, `name`, and `description`.
- API Gateway uses the default SAM `Prod` stage.
- Each CRUD endpoint is backed by a separate Lambda function to match the stated objective.
- Swagger UI loads its frontend assets from the public `unpkg` CDN at runtime.

## Sample cURL Requests

Set the deployed base URL:

```bash
export API_BASE_URL="https://<api-id>.execute-api.<region>.amazonaws.com/Prod"
```

Create item:

```bash
curl -X POST "$API_BASE_URL/items" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Notebook",
    "description": "Blue hardcover notebook"
  }'
```

Get item:

```bash
curl "$API_BASE_URL/items/<itemId>"
```

Update item:

```bash
curl -X PUT "$API_BASE_URL/items/<itemId>" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Notebook v2",
    "description": "Blue hardcover notebook with elastic band"
  }'
```

Delete item:

```bash
curl -X DELETE "$API_BASE_URL/items/<itemId>"
```

## Sample Postman Requests

### Create Item

- Method: `POST`
- URL: `{{baseUrl}}/items`
- Body:

```json
{
  "name": "Notebook",
  "description": "Blue hardcover notebook"
}
```

### Get Item

- Method: `GET`
- URL: `{{baseUrl}}/items/{{itemId}}`

### Update Item

- Method: `PUT`
- URL: `{{baseUrl}}/items/{{itemId}}`
- Body:

```json
{
  "name": "Notebook v2",
  "description": "Blue hardcover notebook with elastic band"
}
```

### Delete Item

- Method: `DELETE`
- URL: `{{baseUrl}}/items/{{itemId}}`

## Notes

- The Lambda uses the default AWS SDK credential and region resolution chain.
- DynamoDB reads are strongly consistent for `GET /items/{itemId}`.
- Structured error responses include the Lambda request ID for easier tracing.

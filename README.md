# grpc-mini-online-shop

Experimental mini online shop architecture using:

- REST API Gateway for external calls
- gRPC for internal service-to-service communication
- SQL Server for order persistence

## Services

- `ApiGateway` (HTTP endpoint: `POST /api/orders`)
- `OrderService` (gRPC orchestrator + SQL Server persistence)
- `InventoryService` (gRPC stock checks)
- `PaymentService` (gRPC payment simulation)
- `NotificationService` (gRPC notification simulation)

## Business Flow

1. API Gateway receives create-order request.
2. Gateway calls `OrderService` via gRPC.
3. `OrderService` calls `InventoryService` via gRPC.
4. `OrderService` calls `PaymentService` via gRPC.
5. `OrderService` saves order and items to SQL Server.
6. `OrderService` calls `NotificationService` via gRPC.

## Run

Run each service in separate terminal:

`dotnet run --project InventoryService`

`dotnet run --project PaymentService`

`dotnet run --project NotificationService`

`dotnet run --project OrderService`

`dotnet run --project ApiGateway`

## Docker deployment

Run everything (API Gateway + 4 gRPC services + SQL Server):

`docker compose up --build -d`

Gateway is available at:

- `http://localhost:8080`

Create order request:

`POST http://localhost:8080/api/orders`

Stop containers:

`docker compose down`

## Sample request scripts

- PowerShell: `scripts/sample-order.ps1`
- curl/bash: `scripts/sample-order.sh`

Examples:

`powershell -ExecutionPolicy Bypass -File .\scripts\sample-order.ps1`

`bash ./scripts/sample-order.sh`

Both scripts send `x-correlation-id`, and that ID is propagated across Gateway -> OrderService -> Inventory/Payment/Notification for end-to-end tracing in logs.

using Order;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddGrpcClient<OrderGrpc.OrderGrpcClient>(options =>
{
    options.Address = new Uri(builder.Configuration["Services:Order"] ?? "http://localhost:5104");
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapPost("/api/orders", async (CreateOrderRequest request, HttpContext httpContext, ILogger<Program> logger, OrderGrpc.OrderGrpcClient client, CancellationToken cancellationToken) =>
{
    const string correlationHeader = "x-correlation-id";
    var incomingCorrelationId = httpContext.Request.Headers[correlationHeader].ToString();
    var correlationId = string.IsNullOrWhiteSpace(incomingCorrelationId) ? Guid.NewGuid().ToString("N") : incomingCorrelationId;
    httpContext.Response.Headers[correlationHeader] = correlationId;

    logger.LogDebug("Gateway received create order request. CorrelationId: {CorrelationId}", correlationId);

    var grpcRequest = new PlaceOrderRequest
    {
        UserId = request.UserId,
        Email = request.Email
    };

    grpcRequest.Items.AddRange(request.Items.Select(item => new OrderItemInput
    {
        ProductId = item.ProductId,
        Name = item.Name,
        Quantity = item.Quantity,
        UnitPrice = (double)item.UnitPrice
    }));

    var grpcHeaders = new Grpc.Core.Metadata
    {
        { correlationHeader, correlationId }
    };

    var response = await client.PlaceOrderAsync(grpcRequest, headers: grpcHeaders, cancellationToken: cancellationToken);
    logger.LogDebug("Gateway received order response for CorrelationId {CorrelationId}. Status: {Status}", correlationId, response.Status);
    return Results.Ok(new { response.OrderId, response.Status, response.TotalAmount, response.Message });
});

app.MapGet("/", () => Results.Ok("API Gateway is running. POST /api/orders"));

app.Run();

public sealed record CreateOrderRequest(string UserId, string Email, List<CreateOrderItemRequest> Items);
public sealed record CreateOrderItemRequest(string ProductId, string Name, int Quantity, decimal UnitPrice);

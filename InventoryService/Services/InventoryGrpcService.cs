using Grpc.Core;
using Inventory;

namespace InventoryService.Services;

public class InventoryGrpcService(ILogger<InventoryGrpcService> logger) : InventoryGrpc.InventoryGrpcBase
{
    public override Task<CheckStockResponse> CheckStock(CheckStockRequest request, ServerCallContext context)
    {
        var correlationId = context.RequestHeaders.FirstOrDefault(h => h.Key == "x-correlation-id")?.Value ?? "missing";
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId });
        logger.LogDebug("Inventory CheckStock called for product {ProductId} with quantity {Quantity}", request.ProductId, request.Quantity);
        var isAvailable = request.Quantity <= 10;
        logger.LogInformation(
            "Checking stock for product {ProductId}, quantity {Quantity}, available: {IsAvailable}",
            request.ProductId,
            request.Quantity,
            isAvailable);

        return Task.FromResult(new CheckStockResponse
        {
            IsAvailable = isAvailable,
            Message = isAvailable ? "Stock available" : "Insufficient stock"
        });
    }
}

using Grpc.Core;
using Inventory;
using Notification;
using Order;
using OrderService.Data;
using OrderService.Models;
using Payment;

namespace OrderService.Services;

public class OrderGrpcService(
    ILogger<OrderGrpcService> logger,
    OrderDbContext dbContext,
    InventoryGrpc.InventoryGrpcClient inventoryClient,
    PaymentGrpc.PaymentGrpcClient paymentClient,
    NotificationGrpc.NotificationGrpcClient notificationClient) : OrderGrpc.OrderGrpcBase
{
    public override async Task<PlaceOrderResponse> PlaceOrder(PlaceOrderRequest request, ServerCallContext context)
    {
        const string correlationHeader = "x-correlation-id";
        var correlationId = context.RequestHeaders.FirstOrDefault(h => h.Key == correlationHeader)?.Value;
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = Guid.NewGuid().ToString("N");
        }

        var downstreamHeaders = new Metadata
        {
            { correlationHeader, correlationId }
        };

        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId
        });

        logger.LogDebug("Starting PlaceOrder for user {UserId} with {ItemCount} items", request.UserId, request.Items.Count);

        if (!Guid.TryParse(request.UserId, out var userId))
        {
            logger.LogDebug("PlaceOrder rejected because UserId is invalid: {UserId}", request.UserId);
            return new PlaceOrderResponse { Status = "Rejected", Message = "Invalid user id" };
        }

        if (request.Items.Count == 0)
        {
            logger.LogDebug("PlaceOrder rejected because no items were provided for user {UserId}", request.UserId);
            return new PlaceOrderResponse { Status = "Rejected", Message = "Order must contain at least one item" };
        }

        foreach (var item in request.Items)
        {
            logger.LogDebug("Checking inventory for product {ProductId}, quantity {Quantity}", item.ProductId, item.Quantity);
            var stock = await inventoryClient.CheckStockAsync(new CheckStockRequest
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity
            }, headers: downstreamHeaders, cancellationToken: context.CancellationToken);

            if (!stock.IsAvailable)
            {
                logger.LogDebug("Inventory check failed for product {ProductId}: {Message}", item.ProductId, stock.Message);
                return new PlaceOrderResponse
                {
                    Status = "Rejected",
                    Message = $"Inventory check failed for product {item.ProductId}: {stock.Message}"
                };
            }
        }

        var total = request.Items.Sum(x => x.Quantity * (decimal)x.UnitPrice);
        var orderId = Guid.NewGuid();
        logger.LogDebug("Inventory checks passed. Calculated total {Total} for order {OrderId}", total, orderId);

        var payment = await paymentClient.ChargeAsync(new ChargeRequest
        {
            OrderId = orderId.ToString(),
            UserId = userId.ToString(),
            Amount = (double)total
        }, headers: downstreamHeaders, cancellationToken: context.CancellationToken);
        logger.LogDebug("Payment response for order {OrderId}: success={IsSuccess}", orderId, payment.IsSuccess);

        if (!payment.IsSuccess)
        {
            logger.LogDebug("PlaceOrder rejected by payment service for order {OrderId}: {Message}", orderId, payment.Message);
            return new PlaceOrderResponse { Status = "Rejected", Message = payment.Message };
        }

        var order = new OrderEntity
        {
            Id = orderId,
            UserId = userId,
            Email = request.Email,
            TotalAmount = total,
            Status = "Paid",
            CreatedAtUtc = DateTime.UtcNow,
            Items = request.Items.Select(item => new OrderItemEntity
            {
                Id = Guid.NewGuid(),
                ProductId = Guid.TryParse(item.ProductId, out var productId) ? productId : Guid.Empty,
                Name = item.Name,
                Quantity = item.Quantity,
                UnitPrice = (decimal)item.UnitPrice
            }).ToList()
        };

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(context.CancellationToken);
        logger.LogDebug("Order {OrderId} persisted to SQL Server", orderId);

        await notificationClient.SendOrderNotificationAsync(new OrderNotificationRequest
        {
            OrderId = orderId.ToString(),
            UserId = userId.ToString(),
            Email = request.Email,
            Message = "Your order has been placed successfully."
        }, headers: downstreamHeaders, cancellationToken: context.CancellationToken);
        logger.LogDebug("Notification request sent for order {OrderId}", orderId);

        return new PlaceOrderResponse
        {
            OrderId = orderId.ToString(),
            Status = "Completed",
            TotalAmount = (double)total,
            Message = "Order placed successfully"
        };
    }
}

using Grpc.Core;
using Notification;

namespace NotificationService.Services;

public class NotificationGrpcService(ILogger<NotificationGrpcService> logger) : NotificationGrpc.NotificationGrpcBase
{
    public override Task<OrderNotificationResponse> SendOrderNotification(OrderNotificationRequest request, ServerCallContext context)
    {
        var correlationId = context.RequestHeaders.FirstOrDefault(h => h.Key == "x-correlation-id")?.Value ?? "missing";
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId });
        logger.LogDebug("Notification SendOrderNotification called for order {OrderId}", request.OrderId);
        logger.LogInformation("Notification for order {OrderId} sent to {Email}", request.OrderId, request.Email);
        return Task.FromResult(new OrderNotificationResponse { Sent = true });
    }
}

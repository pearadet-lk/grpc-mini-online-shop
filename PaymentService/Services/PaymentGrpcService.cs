using Grpc.Core;
using Payment;

namespace PaymentService.Services;

public class PaymentGrpcService(ILogger<PaymentGrpcService> logger) : PaymentGrpc.PaymentGrpcBase
{
    public override Task<ChargeResponse> Charge(ChargeRequest request, ServerCallContext context)
    {
        var correlationId = context.RequestHeaders.FirstOrDefault(h => h.Key == "x-correlation-id")?.Value ?? "missing";
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId });
        logger.LogDebug("Payment Charge called for order {OrderId} and user {UserId}", request.OrderId, request.UserId);
        var isSuccess = request.Amount > 0;
        logger.LogInformation("Payment request for order {OrderId}, user {UserId}, amount {Amount}", request.OrderId, request.UserId, request.Amount);

        return Task.FromResult(new ChargeResponse
        {
            IsSuccess = isSuccess,
            TransactionId = isSuccess ? Guid.NewGuid().ToString("N") : string.Empty,
            Message = isSuccess ? "Payment successful" : "Invalid payment amount"
        });
    }
}

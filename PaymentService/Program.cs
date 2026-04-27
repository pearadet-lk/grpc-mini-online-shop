using Microsoft.AspNetCore.Server.Kestrel.Core;
using PaymentService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5102, o => o.Protocols = HttpProtocols.Http2);
});

var app = builder.Build();

app.MapGrpcService<PaymentGrpcService>();
app.MapGet("/", () => "Payment gRPC service is running.");

app.Run();

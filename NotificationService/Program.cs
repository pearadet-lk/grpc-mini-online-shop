using Microsoft.AspNetCore.Server.Kestrel.Core;
using NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5103, o => o.Protocols = HttpProtocols.Http2);
});

var app = builder.Build();

app.MapGrpcService<NotificationGrpcService>();
app.MapGet("/", () => "Notification gRPC service is running.");

app.Run();

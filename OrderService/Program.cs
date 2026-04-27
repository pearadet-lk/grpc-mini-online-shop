using Inventory;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Notification;
using OrderService.Data;
using OrderService.Services;
using Payment;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("OrderDb")));

builder.Services.AddGrpcClient<InventoryGrpc.InventoryGrpcClient>(options =>
{
    options.Address = new Uri(builder.Configuration["Services:Inventory"] ?? "http://localhost:5101");
});

builder.Services.AddGrpcClient<PaymentGrpc.PaymentGrpcClient>(options =>
{
    options.Address = new Uri(builder.Configuration["Services:Payment"] ?? "http://localhost:5102");
});

builder.Services.AddGrpcClient<NotificationGrpc.NotificationGrpcClient>(options =>
{
    options.Address = new Uri(builder.Configuration["Services:Notification"] ?? "http://localhost:5103");
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5104, o => o.Protocols = HttpProtocols.Http2);
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    db.Database.EnsureCreated();
}

app.MapGrpcService<OrderGrpcService>();
app.MapGet("/", () => "Order gRPC service is running.");

app.Run();

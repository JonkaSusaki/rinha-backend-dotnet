using System.Threading.Channels;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NRedisStack;
using StackExchange.Redis;
using Workers;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddSingleton<IDatabase>(sp =>
{
    ConnectionMultiplexer redis = ConnectionMultiplexer.Connect("localhost");
    return redis.GetDatabase();
});
builder.Services.AddHostedService<PaymentWorker>();
builder.Services.AddSingleton(Channel.CreateUnbounded<PaymentDTO>());
builder.Services.AddHttpClient("default", client =>
{
    client.BaseAddress = new Uri("http://payment-processor-default:8080");
});
builder.Services.AddHttpClient("fallback", client =>
{
    client.BaseAddress = new Uri("http://payment-processor-fallback:8080");
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapPost("/payments", ([FromBody] PaymentDTO request, Channel<PaymentDTO> channel) =>
{
    var written = channel.Writer.TryWrite(request);
    if (written)
    {
        return "Accepted";
    }

    return "Error";
})
.WithName("Payments");

app.Run();

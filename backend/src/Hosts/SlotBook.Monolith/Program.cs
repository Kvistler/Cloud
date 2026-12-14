using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using Scalar.AspNetCore;
using SlotBook.Booking;
using SlotBook.Catalog;
using SlotBook.Identity;
using SlotBook.Shared.Auth;
using SlotBook.Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ---------- Сервіси ----------
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddSlotBookAuth(config);
builder.Services.AddSlotBookMessaging(config);

// Модулі моноліту. У мікросервісній версії кожен з них стане окремим хостом.
builder.Services
    .AddIdentityModule(config)
    .AddCatalogModule(config)
    .AddBookingModule(config);

var allowedOrigins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

// За nginx (Elastic Beanstalk) і CloudFront: беремо реальну схему/IP з X-Forwarded-* заголовків.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

// ---------- Конвеєр ----------
app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.MapScalarApiReference(o => o.WithTitle("SlotBook API"));

app.MapGet("/", () => Results.Ok(new { service = "SlotBook.Monolith", status = "ok" })).ExcludeFromDescription();
app.MapHealthChecks("/health");
app.MapHealthChecks("/api/health");

app.MapIdentityModule();
app.MapCatalogModule();
app.MapBookingModule();

// Міграції та початкові дані
if (config.GetValue("ApplyMigrationsOnStartup", true))
{
    await app.Services.InitializeIdentityModuleAsync(config);
    await app.Services.InitializeCatalogModuleAsync(config);
    await app.Services.InitializeBookingModuleAsync();
}

app.Run();

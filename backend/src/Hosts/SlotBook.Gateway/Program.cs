var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "Gateway", status = "ok" }));
app.MapHealthChecks("/health");
app.MapHealthChecks("/api/health");
app.MapReverseProxy();
app.Run();

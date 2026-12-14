using SlotBook.Catalog;
using SlotBook.Shared.Auth;
using SlotBook.Shared.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddSlotBookAuth(builder.Configuration);
builder.Services.AddCatalogModule(builder.Configuration);

var app = builder.Build();
app.UseServiceDefaults("Catalog");
app.MapCatalogModule();

if (app.ShouldInitialize())
    await app.Services.InitializeCatalogModuleAsync(app.Configuration);

app.Run();

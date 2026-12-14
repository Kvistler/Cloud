using SlotBook.Booking;
using SlotBook.Catalog;
using SlotBook.Identity;
using SlotBook.Notifications;
using SlotBook.Shared.Auth;
using SlotBook.Shared.Hosting;
using SlotBook.Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.AddServiceDefaults();
builder.Services.AddSlotBookAuth(config);
builder.Services.AddSlotBookMessaging(config);

builder.Services
    .AddIdentityModule(config)
    .AddCatalogModule(config)
    .AddBookingModule(config)
    .AddNotificationsModule(config);

var app = builder.Build();
app.UseServiceDefaults("Monolith");

app.MapIdentityModule();
app.MapCatalogModule();
app.MapBookingModule();
app.MapNotificationsModule();

if (app.ShouldInitialize())
{
    await app.Services.InitializeIdentityModuleAsync(config);
    await app.Services.InitializeCatalogModuleAsync(config);
    await app.Services.InitializeBookingModuleAsync();
    await app.Services.InitializeNotificationsModuleAsync();
}

app.Run();

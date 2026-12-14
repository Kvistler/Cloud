using SlotBook.Notifications;
using SlotBook.Shared.Auth;
using SlotBook.Shared.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddSlotBookAuth(builder.Configuration);
builder.Services.AddNotificationsModule(builder.Configuration);

var app = builder.Build();
app.UseServiceDefaults("Notifications");
app.MapNotificationsModule();

if (app.ShouldInitialize())
    await app.Services.InitializeNotificationsModuleAsync();

app.Run();

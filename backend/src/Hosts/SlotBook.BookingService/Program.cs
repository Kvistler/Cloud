using SlotBook.Booking;
using SlotBook.Shared.Auth;
using SlotBook.Shared.Hosting;
using SlotBook.Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddSlotBookAuth(builder.Configuration);
builder.Services.AddSlotBookMessaging(builder.Configuration);
builder.Services
    .AddBookingModule(builder.Configuration)
    .AddCatalogHttpClient(builder.Configuration);

var app = builder.Build();
app.UseServiceDefaults("Booking");
app.MapBookingModule();

if (app.ShouldInitialize())
    await app.Services.InitializeBookingModuleAsync();

app.Run();

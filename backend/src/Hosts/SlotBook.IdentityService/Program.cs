using SlotBook.Identity;
using SlotBook.Shared.Auth;
using SlotBook.Shared.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddSlotBookAuth(builder.Configuration);
builder.Services.AddIdentityModule(builder.Configuration);

var app = builder.Build();
app.UseServiceDefaults("Identity");
app.MapIdentityModule();

if (app.ShouldInitialize())
    await app.Services.InitializeIdentityModuleAsync(app.Configuration);

app.Run();

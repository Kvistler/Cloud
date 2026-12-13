using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SlotBook.Identity.Data;
using SlotBook.Identity.Endpoints;
using SlotBook.Identity.Services;
using SlotBook.Shared.Auth;
using SlotBook.Shared.Web;

namespace SlotBook.Identity;

public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<IdentityDb>(o => o.UseModulePostgres(config, IdentityDb.Schema));

        services
            .AddIdentityCore<AppUser>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequireUppercase = false;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<IdentityDb>();

        services.AddSingleton<TokenService>();
        return services;
    }

    public static IEndpointRouteBuilder MapIdentityModule(this IEndpointRouteBuilder app) => app.MapAuthEndpoints();

    /// <summary>Застосовує міграції, створює ролі та адміністратора з конфігурації (Admin:Email / Admin:Password).</summary>
    public static async Task InitializeIdentityModuleAsync(this IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<IdentityDb>().Database.MigrateAsync();

        var roles = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in new[] { Roles.User, Roles.Admin })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole<Guid>(role));

        var email = config["Admin:Email"];
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email)) return;

        var users = sp.GetRequiredService<UserManager<AppUser>>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("IdentityModule");

        // Користувач з цим email уже є (наприклад, зареєструвався сам) — просто видаємо йому роль Admin.
        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await users.IsInRoleAsync(existing, Roles.Admin))
            {
                await users.AddToRoleAsync(existing, Roles.Admin);
                logger.LogInformation("Admin role granted to existing user {Email}", email);
            }
            return;
        }

        if (string.IsNullOrWhiteSpace(password)) return;

        var admin = new AppUser { Email = email, UserName = email, DisplayName = "Administrator", EmailConfirmed = true };
        var result = await users.CreateAsync(admin, password);
        if (result.Succeeded)
            await users.AddToRolesAsync(admin, [Roles.User, Roles.Admin]);
        else
            logger.LogWarning("Admin user was not created: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}

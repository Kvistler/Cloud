using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using SlotBook.Identity.Data;
using SlotBook.Identity.Services;
using SlotBook.Shared.Auth;
using SlotBook.Shared.Web;

namespace SlotBook.Identity.Endpoints;

public sealed record RegisterRequest(string Email, string Password, string DisplayName);
public sealed record LoginRequest(string Email, string Password);
public sealed record UserDto(Guid Id, string Email, string DisplayName, string[] Roles);
public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, UserDto User);

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", Register).AllowAnonymous();
        group.MapPost("/login", Login).AllowAnonymous();
        group.MapGet("/me", Me).RequireAuthorization();

        return app;
    }

    private static async Task<IResult> Register(
        RegisterRequest req, UserManager<AppUser> users, TokenService tokens)
    {
        var errors = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(req.Email) || !req.Email.Contains('@'), "email", "Вкажіть коректний email.")
            .AddIf(string.IsNullOrWhiteSpace(req.DisplayName), "displayName", "Вкажіть ім'я.")
            .AddIf(req.DisplayName?.Length > 100, "displayName", "Ім'я задовге (макс. 100 символів).");
        if (errors.HasErrors) return Results.ValidationProblem(errors.ToDictionary());

        var user = new AppUser
        {
            Email = req.Email!.Trim(),
            UserName = req.Email!.Trim(),
            DisplayName = req.DisplayName!.Trim(),
        };

        var result = await users.CreateAsync(user, req.Password ?? string.Empty);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                errors.Add(e.Code.StartsWith("Password") ? "password" : "email", e.Description);
            return Results.ValidationProblem(errors.ToDictionary());
        }

        await users.AddToRoleAsync(user, Roles.User);
        return Results.Ok(await BuildResponse(user, users, tokens));
    }

    private static async Task<IResult> Login(
        LoginRequest req, UserManager<AppUser> users, TokenService tokens)
    {
        var user = await users.FindByEmailAsync(req.Email?.Trim() ?? string.Empty);
        if (user is null || !await users.CheckPasswordAsync(user, req.Password ?? string.Empty))
            return Results.Problem("Невірний email або пароль.", statusCode: StatusCodes.Status401Unauthorized);

        return Results.Ok(await BuildResponse(user, users, tokens));
    }

    private static async Task<IResult> Me(ClaimsPrincipal principal, UserManager<AppUser> users)
    {
        var user = await users.FindByIdAsync(principal.GetRequiredUserId().ToString());
        if (user is null) return Results.NotFound();
        var roles = await users.GetRolesAsync(user);
        return Results.Ok(new UserDto(user.Id, user.Email!, user.DisplayName, roles.ToArray()));
    }

    private static async Task<AuthResponse> BuildResponse(AppUser user, UserManager<AppUser> users, TokenService tokens)
    {
        var roles = (await users.GetRolesAsync(user)).ToArray();
        var token = tokens.Create(user, roles);
        return new AuthResponse(token.AccessToken, token.ExpiresAt,
            new UserDto(user.Id, user.Email!, user.DisplayName, roles));
    }
}

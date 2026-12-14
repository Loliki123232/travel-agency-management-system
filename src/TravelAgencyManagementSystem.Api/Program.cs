using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TravelAgencyManagementSystem.Api;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Data.DependencyInjection;
using TravelAgencyManagementSystem.Data.Seed;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Infrastructure.DependencyInjection;
using TravelAgencyManagementSystem.Services.DependencyInjection;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.None);

var connection = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connection) && builder.Configuration["POSTGRES_PASSWORD"] is { Length: > 0 } password)
{
    connection = new NpgsqlConnectionStringBuilder
    {
        Host = builder.Configuration["POSTGRES_HOST"] ?? "postgres",
        Database = builder.Configuration["POSTGRES_DB"],
        Username = builder.Configuration["POSTGRES_USER"],
        Password = password,
    }.ConnectionString;
}

if (string.IsNullOrWhiteSpace(connection))
{
    Console.Error.WriteLine("CONFIG_DATABASE: configure ConnectionStrings__DefaultConnection.");
    return 1;
}

builder.Services.AddDataServices(connection);
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices();
builder.Services.AddOpenApi();
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "TravelAgency.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = false;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
    options.Events.OnValidatePrincipal = async context =>
    {
        var clients = context.HttpContext.RequestServices.GetRequiredService<IClientRepository>();
        var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var customer = int.TryParse(id, out var userId)
            ? await clients.GetByIdAsync(userId, context.HttpContext.RequestAborted) : null;

        if (customer is null || context.Principal?.FindFirstValue("password-stamp") != PasswordStamp(customer))
        {
            context.RejectPrincipal();
            return;
        }

        context.ReplacePrincipal(PrincipalFor(customer));
    };
});

builder.Services.AddAuthorizationBuilder().AddPolicy("admin", policy => policy.RequireRole("admin"));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("public-auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
        {
            AutoReplenishment = true, PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
        }));
});

await using var app = builder.Build();
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
    catch (Exception exception)
    {
        // Provider exception messages may contain configuration or user data.
        app.Logger.LogError("API request failed: {ExceptionType}; trace {TraceId}",
            exception.GetType().Name, context.TraceIdentifier);
        if (context.Response.HasStarted) throw;
        context.Response.Clear();
        await Results.Problem(statusCode: 500, title: "Не удалось выполнить операцию.").ExecuteAsync(context);
    }
});

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TourDbContext>();
    try
    {
        await db.Database.OpenConnectionAsync();
        await db.Database.CloseConnectionAsync();
    }
    catch (Exception exception)
    {
        var postgresError = exception.InnerException as PostgresException ?? exception as PostgresException;
        app.Logger.LogError("DATABASE_CONNECTION: {ExceptionType}, SQLSTATE {SqlState}",
            exception.GetType().Name, postgresError?.SqlState);
        return 1;
    }
    try
    {
        await db.Database.MigrateAsync();
    }
    catch (Exception exception)
    {
        app.Logger.LogError("DATABASE_MIGRATION: {ExceptionType}, SQLSTATE {SqlState}",
            exception.GetType().Name, (exception.InnerException as PostgresException ?? exception as PostgresException)?.SqlState);
        return 1;
    }

    if (args is ["grant-first-admin", var email])
    {
        var granted = await Administration.GrantFirstAdminAsync(db, email);
        Console.WriteLine(granted ? "Administrator granted." :
            "Cannot grant first administrator: account not found or an administrator already exists.");
        return granted ? 0 : 1;
    }

    if (builder.Configuration.GetValue("SeedDemoAdmin", false))
    {
        try
        {
            if (await Administration.CreateDemoAdminIfEmptyAsync(db))
                app.Logger.LogInformation("Demo administrator created for a new database.");
        }
        catch (Exception exception)
        {
            app.Logger.LogError("DEMO_ADMIN: {ExceptionType}", exception.GetType().Name);
            return 1;
        }
    }

    if (builder.Configuration.GetValue("SeedDemoData", true))
    {
        try
        {
            await DemoDataSeeder.RefreshAsync(db);
        }
        catch (Exception exception)
        {
            app.Logger.LogError("DEMO_DATA: {ExceptionType}", exception.GetType().Name);
            return 1;
        }
    }
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => TypedResults.Ok(new { status = "ready" }));
app.MapOpenApi();
app.MapAgencyRoutes(PrincipalFor);
app.Logger.LogInformation("Travel Agency API ready.");
await app.RunAsync();
return 0;

static string PasswordStamp(Customer customer) =>
    Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(customer.PasswordHash)));

static ClaimsPrincipal PrincipalFor(Customer customer)
{
    var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, customer.Id.ToString(CultureInfo.InvariantCulture)),
            new Claim("password-stamp", PasswordStamp(customer)),
            new Claim(ClaimTypes.Role, customer.IsAdmin ? "admin" : "client")
        ], CookieAuthenticationDefaults.AuthenticationScheme);
    return new ClaimsPrincipal(identity);
}

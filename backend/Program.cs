using System.Text.Json.Serialization;
using backend.BackgroundServices;
using backend.Caching.Implementations;
using backend.Caching.Interfaces;
using backend.Comparers;
using backend.Configuration;
using backend.Data;
using backend.Data.Repositories.Implementations;
using backend.Data.Repositories.Interfaces;
using backend.Dtos;
using backend.Exceptions;
using backend.Gateways.Implementations;
using backend.Gateways.Interfaces;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

var configuredFrontendOrigin = builder.Configuration["FRONTEND_ORIGIN"];
var frontendOrigins = (string.IsNullOrWhiteSpace(configuredFrontendOrigin)
        ? "http://localhost:5173"
        : configuredFrontendOrigin)
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Select(origin => origin.TrimEnd('/'))
    .ToArray();
var useCrossSiteCookies = !string.IsNullOrWhiteSpace(configuredFrontendOrigin);

builder.Services.AddCors();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.HttpOnly = true;
        // Separate frontend/backend origins require SameSite=None + Secure.
        o.Cookie.SameSite = useCrossSiteCookies ? SameSiteMode.None : SameSiteMode.Lax;
        o.Cookie.SecurePolicy = useCrossSiteCookies
            ? CookieSecurePolicy.Always
            : CookieSecurePolicy.SameAsRequest;
        // This is an API: answer 401/403 instead of redirecting to a login page.
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddHttpClient<IFinnhubGateway, FinnhubGateway>(client =>
{
    client.BaseAddress = new Uri("https://finnhub.io/api/v1/");
    client.DefaultRequestHeaders.Add("X-Finnhub-Token", builder.Configuration["FINNHUB_API_KEY"] ?? "");
});

builder.Services.AddScoped<PortfolioService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<WatchlistService>();
builder.Services.AddScoped<PriceAlertService>();
builder.Services.AddScoped<PriceAlertChecker>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPortfolioRepository, PortfolioRepository>();
builder.Services.AddScoped<IStockRepository, StockRepository>();
builder.Services.AddScoped<IHoldingRepository, HoldingRepository>();
builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
builder.Services.AddScoped<IWatchlistRepository, WatchlistRepository>();
builder.Services.AddScoped<IPriceAlertRepository, PriceAlertRepository>();
builder.Services.AddScoped<IEmailSender, MailKitEmailSender>();
builder.Services.AddSingleton<ICompanyNameCache, CompanyNameCache>();
builder.Services.AddSingleton<IComparer<HoldingResponse>, HoldingValueComparer>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.Configure<PriceAlertOptions>(builder.Configuration.GetSection(PriceAlertOptions.SectionName));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<PriceAlertBackgroundService>();
}

var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("stocks");
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("Backend"))
    .WithMetrics(m => m
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation())
    .WithTracing(t => t
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddNpgsql())
    .WithLogging()
    .UseOtlpExporter();

if (!builder.Environment.IsEnvironment("Testing"))
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo("/keys"));
}

var app = builder.Build();
app.UseExceptionHandler();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
}

app.UseCors(p => p
    .WithOrigins(frontendOrigins)
    .AllowAnyMethod()
    .AllowAnyHeader()
    .AllowCredentials());

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

using Microsoft.AspNetCore.Identity;
using MySqlConnector;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<AuctionRepository>();
builder.Services.AddScoped<BidRepository>();
builder.Services.AddScoped<CarRepository>();
builder.Services.AddScoped<IAuctionRepository>(sp => sp.GetRequiredService<AuctionRepository>());
builder.Services.AddScoped<ICarRepository>(sp => sp.GetRequiredService<CarRepository>());
builder.Services.AddScoped<AuctionCreationService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "SimpleAuctions.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.IdleTimeout = TimeSpan.FromMinutes(30);
});
builder.Services.AddProblemDetails();
var app = builder.Build();
app.UseExceptionHandler();
app.UseSession();
app.MapGet("/", () => Results.Ok(new { message = "Simple Auctions API" }));

// Används av pipelinen för att kontrollera att det driftsatta API:t och databasen fungerar
app.MapGet("/health", async (IConfiguration configuration) =>
{
    try
    {
        await using var connection = new MySqlConnection(configuration.GetConnectionString("AuctionDatabase"));
        await connection.OpenAsync();
        return Results.Ok(new { status = "ok" });
    }
    catch (Exception)
    {
        return Results.Json(new { status = "database unavailable" }, statusCode: 503);
    }
});

app.MapUserEndpoints();
app.MapAuthEndpoints();
app.MapAuctionEndpoints();
app.MapBidEndpoints();
app.MapCarEndpoints();
app.Run();

// Gör Program synlig för testprojektet, så att WebApplicationFactory kan starta API:t i testerna
public partial class Program { }

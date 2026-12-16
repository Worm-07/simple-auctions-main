using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MySqlConnector;

namespace SimpleAuctions.Tests;

// Skickar riktiga HTTP anrop till API:t och kontrollerar statuskoder, svar och vad som sparas i testdatabasen.
// Testdatan återställs före varje test, se TestDatabase.ResetAsync.
[Collection("Database")]
public class ApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string Password = "Hemligt123!";

    public async Task InitializeAsync()
    {
        await TestDatabase.EnsureSchemaAsync();
        await TestDatabase.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static object NewUser(string email) =>
        new { firstName = "Test", lastName = "Person", email, password = Password };

    private static object NewAuction(string regNumber) => new
    {
        car = new
        {
            brand = "Saab",
            model = "900",
            year = 1990,
            mileage = 30000,
            fuelType = "Bensin",
            transmission = "Manuell",
            horsePower = 130,
            regNumber
        },
        description = "Testbil",
        startPrice = 20000
    };

    // Registrerar en ny användare och loggar in. Klienten sparar inloggningscookien till nästa anrop.
    private async Task<HttpClient> LoggedInClientAsync(string email)
    {
        var client = factory.CreateClient();
        (await client.PostAsJsonAsync("/api/users", NewUser(email))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password })).EnsureSuccessStatusCode();
        return client;
    }

    private static async Task<long> CountAsync(string sql)
    {
        await using var connection = await TestDatabase.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    // Hälsa

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Registrering, inloggning och utloggning

    [Fact]
    public async Task Register_NewUser_Returns201()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/users", NewUser("ny@test.se"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1L, await CountAsync("SELECT COUNT(*) FROM users WHERE email = 'ny@test.se'"));
    }

    [Fact]
    public async Task Register_SameEmailTwice_Returns409()
    {
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/users", NewUser("dubbel@test.se"));

        var response = await client.PostAsJsonAsync("/api/users", NewUser("dubbel@test.se"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/users", NewUser("fel@test.se"));

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "fel@test.se", password = "FelLosenord1" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LoginAndLogout_ChangesWhetherUserIsLoggedIn()
    {
        var client = await LoggedInClientAsync("inloggad@test.se");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/login")).StatusCode);

        var logout = await client.DeleteAsync("/api/auth/login");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/login")).StatusCode);
    }

    // Skapa och visa auktion

    [Fact]
    public async Task CreateAuction_NotLoggedIn_Returns401AndSavesNothing()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auctions", NewAuction("XYZ789"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0L, await CountAsync("SELECT COUNT(*) FROM cars WHERE reg_number = 'XYZ789'"));
    }

    [Fact]
    public async Task CreateAuction_LoggedIn_Returns201AndSavesCarAndAuction()
    {
        var client = await LoggedInClientAsync("saljare@test.se");

        var response = await client.PostAsJsonAsync("/api/auctions", NewAuction("xyz 789"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1L, await CountAsync("SELECT COUNT(*) FROM cars WHERE reg_number = 'XYZ789'"));
        Assert.Equal(2L, await CountAsync("SELECT COUNT(*) FROM auctions"));
    }

    [Fact]
    public async Task CreateAuction_CarAlreadyInActiveAuction_Returns409()
    {
        // ABC123 finns i testdatan och har redan en pågående auktion
        var client = await LoggedInClientAsync("saljare@test.se");

        var response = await client.PostAsJsonAsync("/api/auctions", NewAuction("ABC123"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateAuction_InvalidRegNumber_Returns400()
    {
        var client = await LoggedInClientAsync("saljare@test.se");

        var response = await client.PostAsJsonAsync("/api/auctions", NewAuction("AB1234"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAuction_ShowsTitleFromCar()
    {
        var response = await factory.CreateClient().GetAsync("/api/auctions/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Volvo V70 2010", body.GetProperty("title").GetString());
    }

    [Fact]
    public async Task GetAuction_Unknown_Returns404()
    {
        var response = await factory.CreateClient().GetAsync("/api/auctions/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Bud och behörighet

    [Fact]
    public async Task Bid_NotLoggedIn_Returns401AndSavesNothing()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auctions/1/bids", new { amount = 1000 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0L, await CountAsync("SELECT COUNT(*) FROM bids"));
    }

    [Fact]
    public async Task Bid_LoggedIn_Returns201AndSavesBid()
    {
        var client = await LoggedInClientAsync("budgivare@test.se");

        var response = await client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 1000 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1L, await CountAsync("SELECT COUNT(*) FROM bids WHERE auction_id = 1"));
    }

    [Fact]
    public async Task Bid_SellerOnOwnAuction_Returns403()
    {
        var client = await LoggedInClientAsync("saljare@test.se");
        var created = await client.PostAsJsonAsync("/api/auctions", NewAuction("XYZ789"));
        var auction = await created.Content.ReadFromJsonAsync<JsonElement>();
        int auctionId = auction.GetProperty("id").GetInt32();

        var response = await client.PostAsJsonAsync($"/api/auctions/{auctionId}/bids", new { amount = 20000 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}

using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests;

[Collection("Database")]
public class BidRepositoryIntegrationTests : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await TestDatabase.EnsureSchemaAsync();
        await TestDatabase.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static BidRepository CreateRepository()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = TestDatabase.ConnectionString
            })
            .Build();
        return new BidRepository(config);
    }

    private static async Task<object?> ScalarAsync(string sql)
    {
        await using var connection = await TestDatabase.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        return await command.ExecuteScalarAsync();
    }

    [Fact]
    public async Task Create_SellerBidsOnOwnAuction_Returns403()
    {
        var result = await CreateRepository().Create(auctionId: 1, amount: 1000, buyerId: 1);

        Assert.Equal(403, result.Status);
    }

    [Fact]
    public async Task Create_BelowStartPrice_Returns400AndSavesNoBid()
    {
        var result = await CreateRepository().Create(auctionId: 1, amount: 500, buyerId: 2);

        Assert.Equal(400, result.Status);
        Assert.Equal(0L, Convert.ToInt64(await ScalarAsync("SELECT COUNT(*) FROM bids")));
    }

    [Fact]
    public async Task Create_UnknownAuction_Returns404()
    {
        var result = await CreateRepository().Create(auctionId: 999, amount: 1000, buyerId: 2);

        Assert.Equal(404, result.Status);
    }

    [Fact]
    public async Task Create_SecondBidBelowMinimumIncrement_Returns400()
    {
        var repository = CreateRepository();
        await repository.Create(auctionId: 1, amount: 1000, buyerId: 2);

        var result = await repository.Create(auctionId: 1, amount: 1050, buyerId: 3);

        Assert.Equal(400, result.Status);
        Assert.Equal(1000L, Convert.ToInt64(await ScalarAsync("SELECT current_bid FROM auctions WHERE id = 1")));
    }

    [Fact]
    public async Task Create_LeadingBidderBidsAgain_Returns400()
    {
        var repository = CreateRepository();
        await repository.Create(auctionId: 1, amount: 1000, buyerId: 2);

        var result = await repository.Create(auctionId: 1, amount: 1200, buyerId: 2);

        Assert.Equal(400, result.Status);
    }

    [Fact]
    public async Task Create_BidInLastMinute_ExtendsEndTimeBy60Seconds()
    {
        await using (var connection = await TestDatabase.OpenAsync())
        await using (var command = new MySqlCommand(
            "UPDATE auctions SET end_time = UTC_TIMESTAMP(6) + INTERVAL 30 SECOND WHERE id = 1", connection))
            await command.ExecuteNonQueryAsync();
        var before = (DateTime)(await ScalarAsync("SELECT end_time FROM auctions WHERE id = 1"))!;

        var result = await CreateRepository().Create(auctionId: 1, amount: 1000, buyerId: 2);

        var after = (DateTime)(await ScalarAsync("SELECT end_time FROM auctions WHERE id = 1"))!;
        Assert.Equal(201, result.Status);
        Assert.Equal(TimeSpan.FromSeconds(60), after - before);
    }

    [Fact]
    public async Task Create_ValidFirstBid_Returns201AndUpdatesCurrentBid()
    {
        var repository = CreateRepository();

        var result = await repository.Create(auctionId: 1, amount: 1000, buyerId: 2);

        Assert.Equal(201, result.Status);
        Assert.NotNull(result.Bid);

        await using var connection = await TestDatabase.OpenAsync();
        await using var command = new MySqlCommand("SELECT current_bid FROM auctions WHERE id = 1", connection);
        var currentBid = await command.ExecuteScalarAsync();
        Assert.Equal(1000L, Convert.ToInt64(currentBid));
    }
}

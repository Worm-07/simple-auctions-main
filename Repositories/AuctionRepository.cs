using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public class AuctionRepository(IConfiguration configuration) : IAuctionRepository
{
    private const string Columns =
        "id, car_id, seller_id, start_price, minimum_bid_increment, current_bid, start_time, end_time, description";

    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Auction>> GetAll()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand($"SELECT {Columns} FROM auctions ORDER BY id;", connection);
        await using var reader = await command.ExecuteReaderAsync();
        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));
        return auctions;
    }

    public async Task<Auction?> GetById(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand($"SELECT {Columns} FROM auctions WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadAuction(reader) : null;
    }

    public async Task<bool> HasActiveAuctionForCar(int carId, DateTimeOffset now)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM auctions WHERE car_id = @car AND end_time > @now;", connection);
        command.Parameters.AddWithValue("@car", carId);
        command.Parameters.AddWithValue("@now", now.UtcDateTime);
        long count = Convert.ToInt64(await command.ExecuteScalarAsync());
        return count > 0;
    }

    public async Task<Auction> Create(int carId, int sellerId, ValidatedAuction auction)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            INSERT INTO auctions (car_id, seller_id, description, start_price, minimum_bid_increment, start_time, end_time)
            VALUES (@car, @seller, @description, @startprice, @increment, @start, @end);
            """, connection);
        command.Parameters.AddWithValue("@car", carId);
        command.Parameters.AddWithValue("@seller", sellerId);
        command.Parameters.AddWithValue("@description", (object?)auction.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("@startprice", auction.StartPrice);
        command.Parameters.AddWithValue("@increment", auction.MinimumBidIncrement);
        command.Parameters.AddWithValue("@start", auction.StartTime.UtcDateTime);
        command.Parameters.AddWithValue("@end", auction.EndTime.UtcDateTime);
        await command.ExecuteNonQueryAsync();
        return new Auction(checked((int)command.LastInsertedId), carId, sellerId, auction.StartPrice,
            auction.MinimumBidIncrement, null, auction.StartTime, auction.EndTime, auction.Description);
    }

    private static Auction ReadAuction(MySqlDataReader reader) => new(
        reader.GetInt32("id"),
        reader.GetInt32("car_id"),
        reader.GetInt32("seller_id"),
        reader.GetInt64("start_price"),
        reader.GetInt64("minimum_bid_increment"),
        reader.IsDBNull(reader.GetOrdinal("current_bid")) ? null : reader.GetInt64("current_bid"),
        new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("start_time"), DateTimeKind.Utc)),
        new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc)),
        reader.IsDBNull(reader.GetOrdinal("description")) ? null : reader.GetString("description"));
}

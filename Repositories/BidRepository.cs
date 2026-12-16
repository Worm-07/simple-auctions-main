using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public class BidRepository(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Bid>> GetByAuction(int auctionId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT id, amount, bid_time, buyer_id, auction_id FROM bids
            WHERE auction_id = @auction ORDER BY amount DESC, id;
            """, connection);
        command.Parameters.AddWithValue("@auction", auctionId);
        await using var reader = await command.ExecuteReaderAsync();
        List<Bid> bids = [];
        while (await reader.ReadAsync())
            bids.Add(new Bid(reader.GetInt32("id"), reader.GetInt64("amount"),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("bid_time"), DateTimeKind.Utc)),
                reader.GetInt32("buyer_id"), reader.GetInt32("auction_id")));
        return bids;
    }

    public async Task<(Bid? Bid, string? Error, int Status)> Create(int auctionId, long amount, int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        long startPrice;
        long minimumBidIncrement;
        long? currentBid;
        int sellerId;
        DateTimeOffset startTime;
        DateTimeOffset endTime;
        await using (var command = new MySqlCommand("""
        SELECT start_price, minimum_bid_increment, current_bid, seller_id, start_time, end_time 
        FROM auctions WHERE id = @id FOR UPDATE;
        """, connection, transaction))
        {
            command.Parameters.AddWithValue("@id", auctionId);
            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return (null, "Auction not found.", 404);
            startPrice = reader.GetInt64("start_price");
            minimumBidIncrement = reader.GetInt64("minimum_bid_increment");
            currentBid = reader.IsDBNull(reader.GetOrdinal("current_bid"))
            ? null
            : reader.GetInt64("current_bid");
            sellerId = reader.GetInt32("seller_id");
            startTime = new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("start_time"), DateTimeKind.Utc));
            endTime = new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc));
        }

        int? leadingBidderId = null;
        await using (var leader = new MySqlCommand("""
        SELECT buyer_id FROM bids
        WHERE auction_id = @id ORDER BY amount DESC, id LIMIT 1;
        """, connection, transaction))
        {
            leader.Parameters.AddWithValue("@id", auctionId);
            if (await leader.ExecuteScalarAsync() is { } buyer)
                leadingBidderId = Convert.ToInt32(buyer);
        }

        var now = DateTimeOffset.UtcNow;

        if (BidRules.IsSeller(buyerId, sellerId))
            return (null, "You cannot bid on your own auction.", 403);

        if (!BidRules.IsOpen(startTime, endTime, now))
            return (null, "The auction is not open for bids.", 400);

        if (BidRules.IsLeadingBidder(buyerId, leadingBidderId))
            return (null, "You already have the highest bid.", 400);

        if (!BidRules.IsValidAmount(amount))
            return (null, "Amount must be between 1 and 10 000 000.", 400);

        string? error = currentBid is null
            ? BidRules.Validate(amount, startPrice)
            : BidRules.ValidateIncrement(amount, currentBid.Value, minimumBidIncrement);
        if (error is not null)
            return (null, error, 400);

        await using var insert = new MySqlCommand("""
            INSERT INTO bids (amount, bid_time, buyer_id, auction_id)
            VALUES (@amount, @time, @buyer, @auction);
            """, connection, transaction);
        insert.Parameters.AddWithValue("@amount", amount);
        insert.Parameters.AddWithValue("@time", now.UtcDateTime);
        insert.Parameters.AddWithValue("@buyer", buyerId);
        insert.Parameters.AddWithValue("@auction", auctionId);
        await insert.ExecuteNonQueryAsync();


        var newEndTime = BidRules.GetNewEndTime(endTime, now);
        await using var update = new MySqlCommand("""
        UPDATE auctions SET current_bid = @amount, end_time = @end_time WHERE id = @id;
        """, connection, transaction);
        update.Parameters.AddWithValue("@amount", amount);
        update.Parameters.AddWithValue("@end_time", newEndTime.UtcDateTime);
        update.Parameters.AddWithValue("@id", auctionId);
        await update.ExecuteNonQueryAsync();

        await transaction.CommitAsync();

        var bid = new Bid(checked((int)insert.LastInsertedId), amount, now, buyerId, auctionId);
        return (bid, null, 201);
    }
}
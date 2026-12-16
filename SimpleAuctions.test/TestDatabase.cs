using MySqlConnector;

namespace SimpleAuctions.Tests;

public static class TestDatabase
{
    public static string ConnectionString { get; } = GetConnectionString();

    private static string GetConnectionString()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
            ?? throw new InvalidOperationException(
                "Sätt miljövariabeln TEST_DB_CONNECTION till testdatabasen.");

        var dbName = new MySqlConnectionStringBuilder(cs).Database;
        if (!dbName.EndsWith("_test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Databasen '{dbName}' heter inte *_test. Testerna vägrar köra.");

        return cs;
    }

    public static async Task<MySqlConnection> OpenAsync()
    {
        var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    public static async Task EnsureSchemaAsync()
    {
        var script = await File.ReadAllTextAsync(FindScript());
        var lines = script.Split('\n').Where(l =>
            !l.TrimStart().StartsWith("CREATE DATABASE", StringComparison.OrdinalIgnoreCase) &&
            !l.TrimStart().StartsWith("USE ", StringComparison.OrdinalIgnoreCase));

        await using var connection = await OpenAsync();
        await using var command = new MySqlCommand(string.Join('\n', lines), connection);
        await command.ExecuteNonQueryAsync();
    }

    public static async Task ResetAsync()
    {
        await using var connection = await OpenAsync();
        await using var command = new MySqlCommand("""
            DELETE FROM bids WHERE id > 0;
            DELETE FROM auctions WHERE id > 0;
            DELETE FROM cars WHERE id > 0;
            DELETE FROM users WHERE id > 0;

            INSERT INTO users (id, first_name, last_name, email, password_hash) VALUES
                (1, 'Sara', 'Säljare', 'sara@test.se', 'x'),
                (2, 'Bo', 'Budgivare', 'bo@test.se', 'x'),
                (3, 'Cia', 'Budgivare', 'cia@test.se', 'x');

            INSERT INTO cars (id, brand, model, year, mileage, fuel_type, transmission, horse_power, reg_number)
                VALUES (1, 'Volvo', 'V70', 2010, 150000, 'Diesel', 'Manuell', 163, 'ABC123');

            INSERT INTO auctions (id, car_id, seller_id, start_price, minimum_bid_increment, current_bid, start_time, end_time)
                VALUES (1, 1, 1, 1000, 100, NULL,
                        UTC_TIMESTAMP(6) - INTERVAL 1 HOUR,
                        UTC_TIMESTAMP(6) + INTERVAL 1 HOUR);
            """, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static string FindScript()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var path = Path.Combine(dir.FullName, "Database", "script.sql");
            if (File.Exists(path)) return path;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Hittar inte Database/script.sql");
    }
}
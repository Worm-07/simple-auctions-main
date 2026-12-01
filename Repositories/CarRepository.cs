using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public class CarRepository(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Car>> GetAll()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT id, brand, model, year, mileage, fuel_type, transmission, horse_power, color, reg_number
            FROM cars ORDER BY id;
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        List<Car> cars = [];
        while (await reader.ReadAsync())
            cars.Add(ReadCar(reader));
        return cars;
    }

    private static Car ReadCar(MySqlDataReader reader) => new(
        reader.GetInt32("id"),
        reader.GetString("brand"),
        reader.GetString("model"),
        reader.GetInt32("year"),
        reader.GetInt32("mileage"),
        reader.GetString("fuel_type"),
        reader.GetString("transmission"),
        reader.GetInt32("horse_power"),
        reader.IsDBNull(reader.GetOrdinal("color")) ? null : reader.GetString("color"),
        reader.GetString("reg_number"));
}

using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public class CarRepository(IConfiguration configuration) : ICarRepository
{
    private const string Columns =
        "id, brand, model, year, mileage, fuel_type, transmission, horse_power, color, reg_number";

    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Car>> GetAll()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand($"SELECT {Columns} FROM cars ORDER BY id;", connection);
        await using var reader = await command.ExecuteReaderAsync();
        List<Car> cars = [];
        while (await reader.ReadAsync())
            cars.Add(ReadCar(reader));
        return cars;
    }

    public async Task<Car?> GetById(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand($"SELECT {Columns} FROM cars WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadCar(reader) : null;
    }

    public async Task<Car?> FindByRegNumber(string regNumber)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand($"SELECT {Columns} FROM cars WHERE reg_number = @reg;", connection);
        command.Parameters.AddWithValue("@reg", regNumber);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadCar(reader) : null;
    }

    public async Task<Car> Create(ValidatedCar car)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            INSERT INTO cars (brand, model, year, mileage, fuel_type, transmission, horse_power, color, reg_number)
            VALUES (@brand, @model, @year, @mileage, @fuel, @transmission, @hp, @color, @reg);
            """, connection);
        command.Parameters.AddWithValue("@brand", car.Brand);
        command.Parameters.AddWithValue("@model", car.Model);
        command.Parameters.AddWithValue("@year", car.Year);
        command.Parameters.AddWithValue("@mileage", car.Mileage);
        command.Parameters.AddWithValue("@fuel", car.FuelType);
        command.Parameters.AddWithValue("@transmission", car.Transmission);
        command.Parameters.AddWithValue("@hp", car.HorsePower);
        command.Parameters.AddWithValue("@color", (object?)car.Color ?? DBNull.Value);
        command.Parameters.AddWithValue("@reg", car.RegNumber);
        await command.ExecuteNonQueryAsync();
        return new Car(checked((int)command.LastInsertedId), car.Brand, car.Model, car.Year, car.Mileage,
            car.FuelType, car.Transmission, car.HorsePower, car.Color, car.RegNumber);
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

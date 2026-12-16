using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public class UserRepository(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<User?> GetByEmail(string email)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT id, first_name, last_name, email, password_hash FROM users WHERE email = @email;", connection);
        command.Parameters.AddWithValue("@email", email);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? ReadUser(reader) : null;
    }

    public async Task<User?> GetById(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT id, first_name, last_name, email, password_hash FROM users WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? ReadUser(reader) : null;
    }

    public async Task<User> Create(string firstName, string lastName, string email, string passwordHash)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "INSERT INTO users (first_name, last_name, email, password_hash) VALUES (@first, @last, @email, @password);", connection);
        command.Parameters.AddWithValue("@first", firstName);
        command.Parameters.AddWithValue("@last", lastName);
        command.Parameters.AddWithValue("@email", email);
        command.Parameters.AddWithValue("@password", passwordHash);
        await command.ExecuteNonQueryAsync();
        return new User(checked((int)command.LastInsertedId), firstName, lastName, email, passwordHash);
    }

    private static User ReadUser(MySqlDataReader reader) => new(
        reader.GetInt32("id"), reader.GetString("first_name"), reader.GetString("last_name"),
        reader.GetString("email"), reader.GetString("password_hash"));
}

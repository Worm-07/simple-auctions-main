namespace SimpleAuctions.Models;

public record User(int Id, string FirstName, string LastName, string Email, string PasswordHash);
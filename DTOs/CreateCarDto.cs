namespace SimpleAuctions.DTOs;

public record CreateCarDto(string? Brand, string? Model, int Year, int Mileage, string? FuelType,
    string? Transmission, int HorsePower, string? Color, string? RegNumber);
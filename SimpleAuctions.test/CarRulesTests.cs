using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class CarRulesTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    // Skapar en giltig bil där man bara ändrar det fält testet handlar om
    private static CreateCarDto Car(
        string? brand = "Volvo",
        string? model = "V70",
        int year = 2012,
        int mileage = 15000,
        string? fuelType = "Diesel",
        string? transmission = "Automat",
        int horsePower = 181,
        string? color = "Svart",
        string? regNumber = "ABC123")
        => new(brand, model, year, mileage, fuelType, transmission, horsePower, color, regNumber);

    // TESTERNA LÄGGS TILL HÄR
}
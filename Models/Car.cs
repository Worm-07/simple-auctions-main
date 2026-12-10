namespace SimpleAuctions.Models;

public record Car(int Id, string Brand, string Model, int Year, int Mileage, string FuelType,
    string Transmission, int HorsePower, string? Color, string RegNumber)
{
    public string Title => $"{Brand} {Model} {Year}";
}

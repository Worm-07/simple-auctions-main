using System.Text.RegularExpressions;
using SimpleAuctions.DTOs;

namespace SimpleAuctions.Rules;

public record ValidatedCar(string Brand, string Model, int Year, int Mileage, string FuelType,
    string Transmission, int HorsePower, string? Color, string RegNumber);

public static class CarRules
{
    public const int FirstCarYear = 1886;
    public static readonly string[] FuelTypes = ["Bensin", "Diesel", "El", "Hybrid", "Laddhybrid", "Gas"];
    public static readonly string[] Transmissions = ["Manuell", "Automat"];
    private static readonly Regex RegNumberFormat = new("^[A-Z]{3}[0-9]{2}[A-Z0-9]$");

    public static (ValidatedCar? Car, string? Error) Validate(CreateCarDto? data, DateTimeOffset now)
    {
        if (data is null)
            return (null, "Car details are required.");

        string brand = data.Brand ?? "";
        string model = data.Model ?? "";
        string regNumber = data.RegNumber ?? "";
        string fuelType = data.FuelType ?? "";
        string transmission = data.Transmission ?? "";
        string? color = data.Color;

        // Cykel 1, märke och modell måste finnas
        brand = brand.Trim();
        model = model.Trim();
        if (brand.Length == 0 || model.Length == 0)
            return (null, "Brand and model are required.");

        // Cykel 2, registreringsnumret sparas med versaler utan mellanslag
        regNumber = regNumber.Replace(" ", "").ToUpperInvariant();

        // Cykel 3, formatet på registreringsnumret
        if (!RegNumberFormat.IsMatch(regNumber))
            return (null, "RegNumber must be three letters, two digits and a final digit or letter.");

        // Cykel 4, årsmodell mellan 1886 och nästa år
        if (data.Year < FirstCarYear || data.Year > now.Year + 1)
            return (null, $"Year must be between {FirstCarYear} and {now.Year + 1}.");

        // Cykel 5, miltal och hästkrafter
        if (data.Mileage < 0)
            return (null, "Mileage must be 0 or more.");
        if (data.HorsePower <= 0)
            return (null, "HorsePower must be greater than 0.");

        // Cykel 6, bränsle och växellåda
        string fuelInput = fuelType.Trim();
        fuelType = FuelTypes.FirstOrDefault(f => f.Equals(fuelInput, StringComparison.OrdinalIgnoreCase)) ?? "";
        if (fuelType.Length == 0)
            return (null, $"FuelType must be one of {string.Join(", ", FuelTypes)}.");

        string transmissionInput = transmission.Trim();
        transmission = Transmissions.FirstOrDefault(t => t.Equals(transmissionInput, StringComparison.OrdinalIgnoreCase)) ?? "";
        if (transmission.Length == 0)
            return (null, $"Transmission must be {string.Join(" or ", Transmissions)}.");

        // Cykel 7, färg är valfri
        color = string.IsNullOrWhiteSpace(color) ? null : color.Trim();

        return (new ValidatedCar(brand, model, data.Year, data.Mileage, fuelType,
            transmission, data.HorsePower, color, regNumber), null);
    }
}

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

    // Cykel 1, märke och modell måste finnas
    [Fact]
    public void Validate_RejectsMissingCar()
    {
        var (car, error) = CarRules.Validate(null, Now);

        Assert.Null(car);
        Assert.Equal("Car details are required.", error);
    }

    [Theory]
    [InlineData("", "V70")]
    [InlineData("   ", "V70")]
    [InlineData(null, "V70")]
    [InlineData("Volvo", "")]
    public void Validate_RejectsMissingBrandOrModel(string? brand, string model)
    {
        var (car, error) = CarRules.Validate(Car(brand: brand, model: model), Now);

        Assert.Null(car);
        Assert.Equal("Brand and model are required.", error);
    }

    [Fact]
    public void Validate_TrimsBrandAndModel()
    {
        var (car, _) = CarRules.Validate(Car(brand: " Volvo ", model: " V70 "), Now);

        Assert.Equal("Volvo", car!.Brand);
        Assert.Equal("V70", car.Model);
    }

    // Cykel 2, registreringsnumret sparas med versaler utan mellanslag
    [Theory]
    [InlineData("abc 123")]
    [InlineData("ABC123")]
    [InlineData(" abc123 ")]
    [InlineData("AbC 1 23")]
    public void Validate_NormalizesRegNumber(string regNumber)
    {
        var (car, _) = CarRules.Validate(Car(regNumber: regNumber), Now);

        Assert.Equal("ABC123", car!.RegNumber);
    }

    // Cykel 3, formatet på registreringsnumret
    [Theory]
    [InlineData("ABC123")]
    [InlineData("ABC12A")]
    public void Validate_AcceptsValidRegNumberFormats(string regNumber)
    {
        var (_, error) = CarRules.Validate(Car(regNumber: regNumber), Now);

        Assert.Null(error);
    }

    [Theory]
    [InlineData("AB1234")]   // för få bokstäver
    [InlineData("ABCD12")]   // för många bokstäver
    [InlineData("ABC1234")]  // för långt
    [InlineData("ABC12")]    // för kort
    [InlineData("ABC1A3")]   // bokstav på fel plats
    [InlineData("")]
    public void Validate_RejectsInvalidRegNumberFormats(string regNumber)
    {
        var (car, error) = CarRules.Validate(Car(regNumber: regNumber), Now);

        Assert.Null(car);
        Assert.Equal("RegNumber must be three letters, two digits and a final digit or letter.", error);
    }

    // Cykel 4, årsmodell mellan 1886 och nästa år (testernas "nu" är år 2030)
    [Theory]
    [InlineData(1886)]
    [InlineData(2012)]
    [InlineData(2031)]
    public void Validate_AcceptsYearBetween1886AndNextYear(int year)
    {
        var (_, error) = CarRules.Validate(Car(year: year), Now);

        Assert.Null(error);
    }

    [Theory]
    [InlineData(1885)]
    [InlineData(2032)]
    public void Validate_RejectsYearOutsideRange(int year)
    {
        var (car, error) = CarRules.Validate(Car(year: year), Now);

        Assert.Null(car);
        Assert.Equal("Year must be between 1886 and 2031.", error);
    }

    // Cykel 5, miltal och hästkrafter
    [Fact]
    public void Validate_AcceptsZeroMileage()
    {
        var (_, error) = CarRules.Validate(Car(mileage: 0), Now);

        Assert.Null(error);
    }

    [Fact]
    public void Validate_RejectsNegativeMileage()
    {
        var (car, error) = CarRules.Validate(Car(mileage: -1), Now);

        Assert.Null(car);
        Assert.Equal("Mileage must be 0 or more.", error);
    }

    [Fact]
    public void Validate_AcceptsHorsePowerOfOne()
    {
        var (_, error) = CarRules.Validate(Car(horsePower: 1), Now);

        Assert.Null(error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Validate_RejectsHorsePowerBelowOne(int horsePower)
    {
        var (car, error) = CarRules.Validate(Car(horsePower: horsePower), Now);

        Assert.Null(car);
        Assert.Equal("HorsePower must be greater than 0.", error);
    }

    // Cykel 6, bränsle och växellåda
    [Theory]
    [InlineData("Bensin")]
    [InlineData("Diesel")]
    [InlineData("El")]
    [InlineData("Hybrid")]
    [InlineData("Laddhybrid")]
    [InlineData("Gas")]
    public void Validate_AcceptsAllFuelTypes(string fuelType)
    {
        var (car, error) = CarRules.Validate(Car(fuelType: fuelType), Now);

        Assert.Null(error);
        Assert.Equal(fuelType, car!.FuelType);
    }

    [Fact]
    public void Validate_AcceptsFuelTypeInAnyCase_AndStoresStandardSpelling()
    {
        var (car, _) = CarRules.Validate(Car(fuelType: "bensin"), Now);

        Assert.Equal("Bensin", car!.FuelType);
    }

    [Theory]
    [InlineData("Etanol")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_RejectsUnknownFuelType(string? fuelType)
    {
        var (car, error) = CarRules.Validate(Car(fuelType: fuelType), Now);

        Assert.Null(car);
        Assert.Equal("FuelType must be one of Bensin, Diesel, El, Hybrid, Laddhybrid, Gas.", error);
    }

    [Theory]
    [InlineData("Manuell")]
    [InlineData("Automat")]
    public void Validate_AcceptsBothTransmissions(string transmission)
    {
        var (_, error) = CarRules.Validate(Car(transmission: transmission), Now);

        Assert.Null(error);
    }

    [Theory]
    [InlineData("CVT")]
    [InlineData("")]
    public void Validate_RejectsUnknownTransmission(string transmission)
    {
        var (car, error) = CarRules.Validate(Car(transmission: transmission), Now);

        Assert.Null(car);
        Assert.Equal("Transmission must be Manuell or Automat.", error);
    }

    // Cykel 7, färg är valfri
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_StoresMissingColorAsNull(string? color)
    {
        var (car, error) = CarRules.Validate(Car(color: color), Now);

        Assert.Null(error);
        Assert.Null(car!.Color);
    }

    [Fact]
    public void Validate_TrimsColor()
    {
        var (car, _) = CarRules.Validate(Car(color: " Svart "), Now);

        Assert.Equal("Svart", car!.Color);
    }

    // Cykel 8, titeln är märke, modell och årsmodell
    [Fact]
    public void Title_IsBrandModelAndYear()
    {
        var car = new Car(1, "Volvo", "V70", 2012, 15000, "Diesel", "Automat", 181, "Svart", "ABC123");

        Assert.Equal("Volvo V70 2012", car.Title);
    }

    // TESTERNA LÄGGS TILL HÄR
}

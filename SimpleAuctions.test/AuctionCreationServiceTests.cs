using NSubstitute;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;
using SimpleAuctions.Services;

namespace SimpleAuctions.Tests;

public class AuctionCreationServiceTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    // Fejkade beroenden, så att testerna kan styra vad "databasen" svarar
    private readonly ICarRepository cars = Substitute.For<ICarRepository>();
    private readonly IAuctionRepository auctions = Substitute.For<IAuctionRepository>();
    private readonly TimeProvider clock = Substitute.For<TimeProvider>();
    private readonly AuctionCreationService service;

    public AuctionCreationServiceTests()
    {
        clock.GetUtcNow().Returns(Now);
        cars.Create(Arg.Any<ValidatedCar>())
            .Returns(call => Task.FromResult(ToCar(42, call.Arg<ValidatedCar>())));
        auctions.Create(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<ValidatedAuction>())
            .Returns(call => Task.FromResult(new Auction(7, call.ArgAt<int>(0), call.ArgAt<int>(1),
                50000, 10, null, Now, Now.AddDays(7), null)));
        service = new AuctionCreationService(cars, auctions, clock);
    }

    private static Car ToCar(int id, ValidatedCar c) => new(id, c.Brand, c.Model, c.Year, c.Mileage,
        c.FuelType, c.Transmission, c.HorsePower, c.Color, c.RegNumber);

    private static CreateAuctionDto Dto(string regNumber = "ABC123", long startPrice = 50000) => new(
        new CreateCarDto("Volvo", "V70", 2012, 15000, "Diesel", "Automat", 181, "Svart", regNumber),
        "Välskött bil", startPrice, null, null, null);

    // Cykel 12, servicen kontrollerar bilen och skapar en ny bil
    [Fact]
    public async Task Create_ReturnsInvalid_AndSavesNothing_WhenCarIsInvalid()
    {
        var result = await service.Create(Dto(regNumber: "OGILTIG"), sellerId: 1);

        Assert.Equal(CreateAuctionStatus.Invalid, result.Status);
        await cars.DidNotReceiveWithAnyArgs().Create(default!);
        await auctions.DidNotReceiveWithAnyArgs().Create(default, default, default!);
    }

    [Fact]
    public async Task Create_ReturnsInvalid_AndSavesNothing_WhenAuctionIsInvalid()
    {
        var result = await service.Create(Dto(startPrice: 0), sellerId: 1);

        Assert.Equal(CreateAuctionStatus.Invalid, result.Status);
        await auctions.DidNotReceiveWithAnyArgs().Create(default, default, default!);
    }

    [Fact]
    public async Task Create_CreatesNewCar_AndAuctionForIt_WhenRegNumberIsNew()
    {
        var result = await service.Create(Dto(regNumber: "abc 123"), sellerId: 1);

        Assert.Equal(CreateAuctionStatus.Created, result.Status);
        await cars.Received(1).Create(Arg.Is<ValidatedCar>(c => c.RegNumber == "ABC123"));
        await auctions.Received(1).Create(Arg.Is(42), Arg.Is(1), Arg.Any<ValidatedAuction>());
    }

    // Cykel 13, befintlig bil återanvänds, eller 409 om den redan är i en aktiv auktion
    [Fact]
    public async Task Create_ReusesExistingCar_WhenItHasNoActiveAuction()
    {
        var existing = new Car(5, "Volvo", "V70", 2012, 15000, "Diesel", "Automat", 181, "Svart", "ABC123");
        cars.FindByRegNumber("ABC123").Returns(Task.FromResult<Car?>(existing));
        auctions.HasActiveAuctionForCar(5, Now).Returns(Task.FromResult(false));

        var result = await service.Create(Dto(), sellerId: 1);

        Assert.Equal(CreateAuctionStatus.Created, result.Status);
        await cars.DidNotReceiveWithAnyArgs().Create(default!);
        await auctions.Received(1).Create(Arg.Is(5), Arg.Is(1), Arg.Any<ValidatedAuction>());
    }

    [Fact]
    public async Task Create_ReturnsConflict_WhenCarAlreadyHasActiveAuction()
    {
        var existing = new Car(5, "Volvo", "V70", 2012, 15000, "Diesel", "Automat", 181, "Svart", "ABC123");
        cars.FindByRegNumber("ABC123").Returns(Task.FromResult<Car?>(existing));
        auctions.HasActiveAuctionForCar(5, Now).Returns(Task.FromResult(true));

        var result = await service.Create(Dto(), sellerId: 1);

        Assert.Equal(CreateAuctionStatus.Conflict, result.Status);
        Assert.Equal("This car is already in an upcoming or ongoing auction.", result.Error);
        await auctions.DidNotReceiveWithAnyArgs().Create(default, default, default!);
    }

    // TESTERNA LÄGGS TILL HÄR
}

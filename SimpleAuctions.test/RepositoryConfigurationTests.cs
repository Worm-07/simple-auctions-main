using Microsoft.Extensions.Configuration;
using NSubstitute;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests;

public class RepositoryConfigurationTests
{
    // Bygger en fejkad konfiguration där vi själva bestämmer vad connection stringen är
    private static IConfiguration CreateConfiguration(string? connectionString)
    {
        var section = Substitute.For<IConfigurationSection>();
        section["AuctionDatabase"].Returns(connectionString);

        var configuration = Substitute.For<IConfiguration>();
        configuration.GetSection("ConnectionStrings").Returns(section);
        return configuration;
    }

    [Fact]
    public void BidRepository_ThrowsWhenConnectionStringIsMissing()
    {
        var configuration = CreateConfiguration(null);

        var exception = Assert.Throws<InvalidOperationException>(() => new BidRepository(configuration));

        Assert.Equal("Missing ConnectionStrings:AuctionDatabase.", exception.Message);
    }

    [Fact]
    public void AuctionRepository_ThrowsWhenConnectionStringIsMissing()
    {
        var configuration = CreateConfiguration(null);

        Assert.Throws<InvalidOperationException>(() => new AuctionRepository(configuration));
    }

    [Fact]
    public void UserRepository_ThrowsWhenConnectionStringIsMissing()
    {
        var configuration = CreateConfiguration(null);

        Assert.Throws<InvalidOperationException>(() => new UserRepository(configuration));
    }

    [Fact]
    public void BidRepository_ReadsConnectionStringFromConfiguration()
    {
        var configuration = CreateConfiguration("Server=fake;Database=test;");

        var repository = new BidRepository(configuration);

        Assert.NotNull(repository);
        configuration.Received(1).GetSection("ConnectionStrings");
    }

    [Fact]
    public void BidRepository_AcceptsEmptyConnectionString_CurrentBehavior()
    {
        // Observation: en tom sträng stoppas inte, felet kommer först vid första databasanropet
        var configuration = CreateConfiguration("");

        var exception = Record.Exception(() => new BidRepository(configuration));

        Assert.Null(exception);
    }
}
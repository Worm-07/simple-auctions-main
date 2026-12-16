using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class CarEndpoints
{
    public static void MapCarEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/cars");
        group.MapGet("", async (CarRepository repository) => Results.Ok(await repository.GetAll()));
    }
}

using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public interface ICarRepository
{
    Task<Car?> FindByRegNumber(string regNumber);
    Task<Car> Create(ValidatedCar car);
}

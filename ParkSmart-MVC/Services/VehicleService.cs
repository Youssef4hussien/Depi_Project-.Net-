using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public record VehicleDto(int Id, string PlateNumber, string? Model, string? Color);

public interface IVehicleService
{
    Task<List<VehicleDto>> GetUserVehiclesAsync(string userId);
    Task<VehicleDto?> GetAsync(string userId, int id);
    Task<Result<int>> AddAsync(string userId, string plate, string? model, string? color);
    Task<Result> UpdateAsync(string userId, int id, string plate, string? model, string? color);
    Task<Result> DeleteAsync(string userId, int id);
}

public class VehicleService : IVehicleService
{
    private readonly ApplicationDbContext _db;

    public VehicleService(ApplicationDbContext db) => _db = db;

    private static string Normalize(string plate) => plate.Trim().ToUpperInvariant();

    public Task<List<VehicleDto>> GetUserVehiclesAsync(string userId) =>
        _db.Vehicles.AsNoTracking()
            .Where(v => v.UserId == userId)
            .OrderBy(v => v.PlateNumber)
            .Select(v => new VehicleDto(v.Id, v.PlateNumber, v.Model, v.Color))
            .ToListAsync();

    public Task<VehicleDto?> GetAsync(string userId, int id) =>
        _db.Vehicles.AsNoTracking()
            .Where(v => v.UserId == userId && v.Id == id)
            .Select(v => new VehicleDto(v.Id, v.PlateNumber, v.Model, v.Color))
            .FirstOrDefaultAsync();

    public async Task<Result<int>> AddAsync(string userId, string plate, string? model, string? color)
    {
        var normalized = Normalize(plate);

        if (await _db.Vehicles.AnyAsync(v => v.UserId == userId && v.PlateNumber == normalized))
            return Result<int>.Fail("You already registered a vehicle with this plate number.");

        var vehicle = new Vehicle
        {
            UserId = userId,
            PlateNumber = normalized,
            Model = string.IsNullOrWhiteSpace(model) ? null : model.Trim(),
            Color = string.IsNullOrWhiteSpace(color) ? null : color.Trim()
        };
        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync();
        return Result<int>.Ok(vehicle.Id);
    }

    public async Task<Result> UpdateAsync(string userId, int id, string plate, string? model, string? color)
    {
        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == id && v.UserId == userId);
        if (vehicle == null) return Result.Fail("Vehicle not found.");

        var normalized = Normalize(plate);
        if (await _db.Vehicles.AnyAsync(v => v.UserId == userId && v.PlateNumber == normalized && v.Id != id))
            return Result.Fail("You already registered a vehicle with this plate number.");

        vehicle.PlateNumber = normalized;
        vehicle.Model = string.IsNullOrWhiteSpace(model) ? null : model.Trim();
        vehicle.Color = string.IsNullOrWhiteSpace(color) ? null : color.Trim();
        await _db.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteAsync(string userId, int id)
    {
        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == id && v.UserId == userId);
        if (vehicle == null) return Result.Fail("Vehicle not found.");

        var inUse = await _db.Reservations.AnyAsync(r => r.VehicleId == id);
        if (inUse)
            return Result.Fail("This vehicle is linked to reservations and cannot be deleted.");

        _db.Vehicles.Remove(vehicle);
        await _db.SaveChangesAsync();
        return Result.Ok();
    }
}

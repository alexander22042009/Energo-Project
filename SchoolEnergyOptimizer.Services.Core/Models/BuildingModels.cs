namespace SchoolEnergyOptimizer.Services.Core.Models;

public record BuildingDto(
    Guid Id,
    string Name,
    string Address,
    decimal TotalAreaSqM,
    string? Description,
    int ZoneCount);

/// <summary>Data for creating or editing a building.</summary>
public record BuildingInput(
    string Name,
    string Address,
    decimal TotalAreaSqM,
    string? Description);

public enum BuildingDeleteResult
{
    Deleted,
    NotFound,
    HasZones
}

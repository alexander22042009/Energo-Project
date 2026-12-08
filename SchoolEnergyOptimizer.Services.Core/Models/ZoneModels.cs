using SchoolEnergyOptimizer.Data.Models.Enums;

namespace SchoolEnergyOptimizer.Services.Core.Models;

public record ZoneDto(
    Guid Id,
    Guid BuildingId,
    string Name,
    int Floor,
    decimal AreaSqM,
    ZoneType ZoneType,
    int MeterPointCount);

/// <summary>Data for creating or editing a zone. The building is chosen when the zone is created.</summary>
public record ZoneInput(
    string Name,
    int Floor,
    decimal AreaSqM,
    ZoneType ZoneType);

public enum ZoneDeleteResult
{
    Deleted,
    NotFound,
    HasMeterPoints
}

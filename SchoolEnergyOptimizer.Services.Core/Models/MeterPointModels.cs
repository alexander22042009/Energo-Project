using SchoolEnergyOptimizer.Data.Models.Enums;

namespace SchoolEnergyOptimizer.Services.Core.Models;

public record MeterPointDto(
    Guid Id,
    Guid ZoneId,
    string ZoneName,
    Guid BuildingId,
    string BuildingName,
    string Name,
    string SerialNumber,
    EnergyType EnergyType,
    bool IsActive,
    int ReadingCount);

/// <summary>Data for creating or editing a meter point. The zone is chosen when the point is created.</summary>
public record MeterPointInput(
    string Name,
    string SerialNumber,
    EnergyType EnergyType,
    bool IsActive);

public enum MeterPointSaveError
{
    NotFound,
    DuplicateSerialNumber
}

public record MeterPointSaveResult(MeterPointDto? MeterPoint, MeterPointSaveError? Error)
{
    public static MeterPointSaveResult Success(MeterPointDto meterPoint) => new(meterPoint, null);

    public static MeterPointSaveResult Fail(MeterPointSaveError error) => new(null, error);
}

public enum MeterPointDeleteResult
{
    Deleted,
    NotFound,
    HasReadings
}

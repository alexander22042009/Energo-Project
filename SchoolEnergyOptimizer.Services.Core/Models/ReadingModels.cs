using SchoolEnergyOptimizer.Data.Models.Enums;

namespace SchoolEnergyOptimizer.Services.Core.Models;

public record ReadingDto(
    Guid Id,
    Guid MeterPointId,
    string MeterPointName,
    string ZoneName,
    string BuildingName,
    EnergyType EnergyType,
    DateTime Timestamp,
    decimal Value,
    decimal CalculatedCost,
    Guid TariffId,
    string TariffName,
    decimal PricePerUnit,
    bool IsNightTariff,
    ReadingSource Source,
    string RecordedBy);

/// <summary>Filter for the readings list. Every part is optional.</summary>
public record ReadingFilter(Guid? MeterPointId, DateTime? From, DateTime? To);

/// <summary>A new reading: how much was used on a meter point, and when.</summary>
public record ReadingInput(Guid MeterPointId, DateTime Timestamp, decimal Value);

public enum ReadingSaveError
{
    MeterPointNotFound,
    MeterPointInactive,
    TimestampInFuture,
    NoTariff
}

public record ReadingSaveResult(ReadingDto? Reading, ReadingSaveError? Error)
{
    public static ReadingSaveResult Success(ReadingDto reading) => new(reading, null);

    public static ReadingSaveResult Fail(ReadingSaveError error) => new(null, error);
}

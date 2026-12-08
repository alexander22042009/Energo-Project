using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Web.Controllers;

/// <summary>
/// Meter points (electricity, heating and water meters) inside a zone.
/// Every signed-in user can see them; only administrators can change them.
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class MeterPointsController : ControllerBase
{
    private readonly IMeterPointService _meterPointService;

    public MeterPointsController(IMeterPointService meterPointService)
    {
        _meterPointService = meterPointService;
    }

    [HttpGet("meter-points")]
    [ProducesResponseType(typeof(IReadOnlyList<MeterPointDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MeterPointDto>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _meterPointService.GetAllAsync(cancellationToken));
    }

    [HttpGet("zones/{zoneId:guid}/meter-points")]
    [ProducesResponseType(typeof(IReadOnlyList<MeterPointDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MeterPointDto>>> GetByZone(Guid zoneId, CancellationToken cancellationToken)
    {
        var meterPoints = await _meterPointService.GetByZoneAsync(zoneId, cancellationToken);
        return meterPoints is null ? NotFound() : Ok(meterPoints);
    }

    [HttpGet("meter-points/{id:guid}")]
    [ProducesResponseType(typeof(MeterPointDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MeterPointDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var meterPoint = await _meterPointService.GetByIdAsync(id, cancellationToken);
        return meterPoint is null ? NotFound() : Ok(meterPoint);
    }

    [HttpPost("zones/{zoneId:guid}/meter-points")]
    [Authorize(Roles = RoleNames.Administrator)]
    [ProducesResponseType(typeof(MeterPointDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MeterPointDto>> Create(Guid zoneId, MeterPointRequest request, CancellationToken cancellationToken)
    {
        var result = await _meterPointService.CreateAsync(zoneId, request.ToInput(), cancellationToken);
        return result.MeterPoint is { } created
            ? CreatedAtAction(nameof(GetById), new { id = created.Id }, created)
            : SaveFailed(result.Error!.Value);
    }

    [HttpPut("meter-points/{id:guid}")]
    [Authorize(Roles = RoleNames.Administrator)]
    [ProducesResponseType(typeof(MeterPointDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MeterPointDto>> Update(Guid id, MeterPointRequest request, CancellationToken cancellationToken)
    {
        var result = await _meterPointService.UpdateAsync(id, request.ToInput(), cancellationToken);
        return result.MeterPoint is { } updated ? Ok(updated) : SaveFailed(result.Error!.Value);
    }

    [HttpDelete("meter-points/{id:guid}")]
    [Authorize(Roles = RoleNames.Administrator)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        return await _meterPointService.DeleteAsync(id, cancellationToken) switch
        {
            MeterPointDeleteResult.Deleted => NoContent(),
            MeterPointDeleteResult.HasReadings => Problem(
                title: "Точката не може да бъде изтрита",
                detail: "Точката има показания. Отбележете я като неактивна, за да се запази историята ѝ.",
                statusCode: StatusCodes.Status409Conflict),
            _ => NotFound()
        };
    }

    private ActionResult SaveFailed(MeterPointSaveError error) => error switch
    {
        MeterPointSaveError.DuplicateSerialNumber => Problem(
            title: "Серийният номер е зает",
            detail: "Вече има измервателна точка с този сериен номер.",
            statusCode: StatusCodes.Status409Conflict),
        _ => NotFound()
    };

    public class MeterPointRequest
    {
        [Required(ErrorMessage = "Въведете име на точката.")]
        [StringLength(200, ErrorMessage = "Името може да е до 200 символа.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Въведете сериен номер.")]
        [StringLength(100, ErrorMessage = "Серийният номер може да е до 100 символа.")]
        public string SerialNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Изберете вид енергия.")]
        [EnumDataType(typeof(EnergyType), ErrorMessage = "Изберете валиден вид енергия.")]
        public EnergyType? EnergyType { get; set; }

        public bool IsActive { get; set; } = true;

        public MeterPointInput ToInput() => new(Name, SerialNumber, EnergyType!.Value, IsActive);
    }
}

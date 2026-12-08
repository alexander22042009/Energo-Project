using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Web.Controllers;

/// <summary>
/// Zones (rooms and areas) inside a building. Every signed-in user can see them; only administrators can change them.
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class ZonesController : ControllerBase
{
    private readonly IZoneService _zoneService;

    public ZonesController(IZoneService zoneService)
    {
        _zoneService = zoneService;
    }

    [HttpGet("buildings/{buildingId:guid}/zones")]
    [ProducesResponseType(typeof(IReadOnlyList<ZoneDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ZoneDto>>> GetByBuilding(Guid buildingId, CancellationToken cancellationToken)
    {
        var zones = await _zoneService.GetByBuildingAsync(buildingId, cancellationToken);
        return zones is null ? NotFound() : Ok(zones);
    }

    [HttpGet("zones/{id:guid}")]
    [ProducesResponseType(typeof(ZoneDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ZoneDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var zone = await _zoneService.GetByIdAsync(id, cancellationToken);
        return zone is null ? NotFound() : Ok(zone);
    }

    [HttpPost("buildings/{buildingId:guid}/zones")]
    [Authorize(Roles = RoleNames.Administrator)]
    [ProducesResponseType(typeof(ZoneDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ZoneDto>> Create(Guid buildingId, ZoneRequest request, CancellationToken cancellationToken)
    {
        var zone = await _zoneService.CreateAsync(buildingId, request.ToInput(), cancellationToken);
        return zone is null
            ? NotFound()
            : CreatedAtAction(nameof(GetById), new { id = zone.Id }, zone);
    }

    [HttpPut("zones/{id:guid}")]
    [Authorize(Roles = RoleNames.Administrator)]
    [ProducesResponseType(typeof(ZoneDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ZoneDto>> Update(Guid id, ZoneRequest request, CancellationToken cancellationToken)
    {
        var zone = await _zoneService.UpdateAsync(id, request.ToInput(), cancellationToken);
        return zone is null ? NotFound() : Ok(zone);
    }

    [HttpDelete("zones/{id:guid}")]
    [Authorize(Roles = RoleNames.Administrator)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        return await _zoneService.DeleteAsync(id, cancellationToken) switch
        {
            ZoneDeleteResult.Deleted => NoContent(),
            ZoneDeleteResult.HasMeterPoints => Problem(
                title: "Зоната не може да бъде изтрита",
                detail: "Зоната има измервателни точки. Първо изтрийте точките ѝ.",
                statusCode: StatusCodes.Status409Conflict),
            _ => NotFound()
        };
    }

    public class ZoneRequest
    {
        [Required(ErrorMessage = "Въведете име на зоната.")]
        [StringLength(200, ErrorMessage = "Името може да е до 200 символа.")]
        public string Name { get; set; } = string.Empty;

        [Range(-5, 100, ErrorMessage = "Етажът трябва да е между -5 и 100.")]
        public int Floor { get; set; }

        [Range(0, 100_000, ErrorMessage = "Площта трябва да е между 0 и 100 000 m².")]
        public decimal AreaSqM { get; set; }

        [Required(ErrorMessage = "Изберете вид на зоната.")]
        [EnumDataType(typeof(ZoneType), ErrorMessage = "Изберете валиден вид на зоната.")]
        public ZoneType? ZoneType { get; set; }

        public ZoneInput ToInput() => new(Name, Floor, AreaSqM, ZoneType!.Value);
    }
}

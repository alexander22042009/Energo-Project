using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Web.Controllers;

/// <summary>
/// School buildings. Every signed-in user can see them; only administrators can change them.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BuildingsController : ControllerBase
{
    private readonly IBuildingService _buildingService;

    public BuildingsController(IBuildingService buildingService)
    {
        _buildingService = buildingService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BuildingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BuildingDto>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _buildingService.GetAllAsync(cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BuildingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BuildingDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var building = await _buildingService.GetByIdAsync(id, cancellationToken);
        return building is null ? NotFound() : Ok(building);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Administrator)]
    [ProducesResponseType(typeof(BuildingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BuildingDto>> Create(BuildingRequest request, CancellationToken cancellationToken)
    {
        var building = await _buildingService.CreateAsync(request.ToInput(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = building.Id }, building);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleNames.Administrator)]
    [ProducesResponseType(typeof(BuildingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BuildingDto>> Update(Guid id, BuildingRequest request, CancellationToken cancellationToken)
    {
        var building = await _buildingService.UpdateAsync(id, request.ToInput(), cancellationToken);
        return building is null ? NotFound() : Ok(building);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleNames.Administrator)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        return await _buildingService.DeleteAsync(id, cancellationToken) switch
        {
            BuildingDeleteResult.Deleted => NoContent(),
            BuildingDeleteResult.HasZones => Problem(
                title: "Сградата не може да бъде изтрита",
                detail: "Сградата има зони. Първо изтрийте или преместете зоните ѝ.",
                statusCode: StatusCodes.Status409Conflict),
            _ => NotFound()
        };
    }

    public class BuildingRequest
    {
        [Required(ErrorMessage = "Въведете име на сградата.")]
        [StringLength(200, ErrorMessage = "Името може да е до 200 символа.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Въведете адрес.")]
        [StringLength(300, ErrorMessage = "Адресът може да е до 300 символа.")]
        public string Address { get; set; } = string.Empty;

        [Range(0, 1_000_000, ErrorMessage = "Площта трябва да е между 0 и 1 000 000 m².")]
        public decimal TotalAreaSqM { get; set; }

        [StringLength(2000, ErrorMessage = "Описанието може да е до 2000 символа.")]
        public string? Description { get; set; }

        public BuildingInput ToInput() => new(Name, Address, TotalAreaSqM, Description);
    }
}

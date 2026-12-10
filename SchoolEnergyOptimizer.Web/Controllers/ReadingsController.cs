using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Web.Controllers;

/// <summary>
/// Meter readings. The cost of each reading is worked out from the tariff valid at that time.
/// Every signed-in user can see them; operators and administrators enter them; only administrators delete them.
/// </summary>
[ApiController]
[Route("api/readings")]
[Authorize]
public class ReadingsController : ControllerBase
{
    private readonly IReadingService _readingService;

    public ReadingsController(IReadingService readingService)
    {
        _readingService = readingService;
    }

    /// <summary>Readings newest first, optionally for one meter point and a period (dates are inclusive).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ReadingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ReadingDto>>> Get(
        [FromQuery] Guid? meterPointId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        if (from is not null && to is not null && from.Value.Date > to.Value.Date)
        {
            ModelState.AddModelError(nameof(to), "Крайната дата трябва да е след началната.");
            return ValidationProblem(ModelState);
        }

        return Ok(await _readingService.GetAsync(new ReadingFilter(meterPointId, from, to), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ReadingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReadingDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var reading = await _readingService.GetByIdAsync(id, cancellationToken);
        return reading is null ? NotFound() : Ok(reading);
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Administrator},{RoleNames.Operator}")]
    [ProducesResponseType(typeof(ReadingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReadingDto>> Create(ReadingRequest request, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var result = await _readingService.CreateAsync(request.ToInput(), userId, cancellationToken);
        if (result.Reading is { } created)
        {
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        switch (result.Error)
        {
            case ReadingSaveError.MeterPointNotFound:
                return NotFound();
            case ReadingSaveError.TimestampInFuture:
                ModelState.AddModelError(nameof(ReadingRequest.Timestamp), "Показанието не може да е за бъдещ момент.");
                return ValidationProblem(ModelState);
            case ReadingSaveError.MeterPointInactive:
                return Problem(
                    title: "Точката е неактивна",
                    detail: "По неактивна измервателна точка не се въвеждат показания.",
                    statusCode: StatusCodes.Status409Conflict);
            default:
                return Problem(
                    title: "Няма валидна тарифа",
                    detail: "За този вид енергия няма тарифа, валидна към избрания момент. Добавете тарифа и опитайте отново.",
                    statusCode: StatusCodes.Status409Conflict);
        }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleNames.Administrator)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        return await _readingService.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
    }

    public class ReadingRequest
    {
        [Required(ErrorMessage = "Изберете измервателна точка.")]
        public Guid? MeterPointId { get; set; }

        [Required(ErrorMessage = "Въведете дата и час на показанието.")]
        public DateTime? Timestamp { get; set; }

        [Required(ErrorMessage = "Въведете стойност.")]
        [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Стойността трябва да е между 0 и 1 000 000.")]
        public decimal? Value { get; set; }

        public ReadingInput ToInput() => new(MeterPointId!.Value, Timestamp!.Value, Value!.Value);
    }
}

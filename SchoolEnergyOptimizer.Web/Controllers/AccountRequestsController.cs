using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Services.Core.Interfaces;
using SchoolEnergyOptimizer.Services.Core.Models;

namespace SchoolEnergyOptimizer.Web.Controllers;

/// <summary>
/// Registration requests that wait for approval. Only administrators can see and review them.
/// </summary>
[ApiController]
[Route("api/account-requests")]
[Authorize(Roles = RoleNames.Administrator)]
public class AccountRequestsController : ControllerBase
{
    private readonly IAccountRequestService _accountRequestService;

    public AccountRequestsController(IAccountRequestService accountRequestService)
    {
        _accountRequestService = accountRequestService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AccountRequestDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AccountRequestDto>>> GetPending(CancellationToken cancellationToken)
    {
        return Ok(await _accountRequestService.GetPendingAsync(cancellationToken));
    }

    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Approve(Guid id, ApproveRequest request)
    {
        return ToResponse(await _accountRequestService.ApproveAsync(id, request.Role));
    }

    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(Guid id)
    {
        return ToResponse(await _accountRequestService.RejectAsync(id));
    }

    private IActionResult ToResponse(ReviewResult result) => result switch
    {
        ReviewResult.Done => NoContent(),
        ReviewResult.InvalidRole => Problem(
            title: "Невалидна роля",
            detail: "Може да се даде роля Оператор, Анализатор или Ръководител.",
            statusCode: StatusCodes.Status400BadRequest),
        ReviewResult.NotPending => Problem(
            title: "Заявката вече е разгледана",
            detail: "Тази заявка вече е одобрена или отхвърлена.",
            statusCode: StatusCodes.Status409Conflict),
        _ => NotFound()
    };

    public class ApproveRequest
    {
        [Required(ErrorMessage = "Изберете роля.")]
        public string Role { get; set; } = string.Empty;
    }
}

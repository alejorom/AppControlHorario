using System.Security.Claims;
using GHL.Application.DTOs;
using GHL.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GHL.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class SessionsController : ControllerBase
{
    private readonly IWorkSessionService _workSessionService;

    public SessionsController(IWorkSessionService workSessionService)
    {
        _workSessionService = workSessionService;
    }

    private string? GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <summary>
    /// Obtiene la sesión de trabajo activa del usuario autenticado.
    /// </summary>
    [HttpGet("current")]
    public async Task<ActionResult<CurrentSessionDto>> GetCurrentSession(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _workSessionService.GetCurrentSessionAsync(userId, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Marca entrada - inicia una nueva jornada laboral.
    /// </summary>
    [HttpPost("clock-in")]
    public async Task<ActionResult<WorkSessionDto>> ClockIn(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _workSessionService.ClockInAsync(userId, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Marca salida - finaliza la jornada laboral activa.
    /// </summary>
    [HttpPost("clock-out")]
    public async Task<ActionResult<WorkSessionDto>> ClockOut(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _workSessionService.ClockOutAsync(userId, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Inicia una pausa durante la jornada activa.
    /// </summary>
    [HttpPost("break/start")]
    public async Task<ActionResult<BreakDto>> StartBreak(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _workSessionService.StartBreakAsync(userId, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Finaliza la pausa activa.
    /// </summary>
    [HttpPost("break/end")]
    public async Task<IActionResult> EndBreak(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        try
        {
            await _workSessionService.EndBreakAsync(userId, cancellationToken);
            return Ok(new { message = "Pausa finalizada correctamente" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Obtiene el historial de jornadas del usuario autenticado.
    /// </summary>
    [HttpGet("history")]
    public async Task<ActionResult<SessionHistoryResponseDto>> GetHistory(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var request = new SessionHistoryRequestDto
        {
            StartDate = startDate,
            EndDate = endDate,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var result = await _workSessionService.GetHistoryAsync(userId, request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Obtiene estadísticas del dashboard del usuario autenticado.
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult<DashboardStatsDto>> GetDashboardStats(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _workSessionService.GetDashboardStatsAsync(userId, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Obtiene el reporte semanal del usuario autenticado.
    /// </summary>
    [HttpGet("report/weekly")]
    public async Task<ActionResult<WeeklyReportDto>> GetWeeklyReport(
        [FromQuery] DateTime? weekStartDate,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _workSessionService.GetWeeklyReportAsync(userId, weekStartDate, cancellationToken);
        return Ok(result);
    }
}

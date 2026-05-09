using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Application.Services;
using EvmMonitor.Infrastructure.Data;

namespace EvmMonitor.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class AlarmsController : ControllerBase
{
    private readonly AlarmService _alarmService;
    private readonly EvmDbContext _db;

    public AlarmsController(AlarmService alarmService, EvmDbContext db)
    {
        _alarmService = alarmService;
        _db = db;
    }

    /// <summary>报警记录列表</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int? areaId, [FromQuery] int? dataTypeId,
        [FromQuery] sbyte? status, [FromQuery] DateTime? startTime,
        [FromQuery] DateTime? endTime, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _alarmService.QueryAsync(
            areaId, dataTypeId, status, startTime, endTime, page, pageSize);
        return Ok(ApiResponse<PagedResult<AlarmDto>>.Ok(result));
    }

    /// <summary>处理报警（确认/处理/关闭）</summary>
    [HttpPut("{id}/handle")]
    public async Task<IActionResult> Handle(long id, [FromBody] HandleAlarmRequest req)
    {
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        var ok = await _alarmService.HandleAsync(id, userId, req.Status, req.Remark);
        if (!ok) return NotFound(ApiResponse.Fail(404, "报警不存在"));
        return Ok(ApiResponse.Ok("处理成功"));
    }
}

public record HandleAlarmRequest(sbyte Status, string? Remark);

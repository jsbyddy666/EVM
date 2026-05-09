using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Application.Services;
using EvmMonitor.Core.Entities;
using EvmMonitor.Infrastructure.Data;

namespace EvmMonitor.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class DeviceController : ControllerBase
{
    private readonly EvmDbContext _db;

    public DeviceController(EvmDbContext db)
    {
        _db = db;
    }

    /// <summary>设备心跳</summary>
    [HttpPost("heartbeat")]
    [AllowAnonymous]
    public async Task<IActionResult> Heartbeat([FromBody] HeartbeatRequest req)
    {
        var device = await _db.EnvDevices.FirstOrDefaultAsync(d => d.DeviceCode == req.DeviceCode);
        if (device == null) return NotFound(ApiResponse.Fail(404, "设备不存在"));

        device.LastHeartbeatAt = DateTime.Now;
        device.OnlineStatus = 1;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("心跳成功"));
    }

    /// <summary>设备列表</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] int? areaId = null)
    {
        var q = _db.EnvDevices.Include(d => d.Area).AsQueryable();
        if (areaId.HasValue) q = q.Where(d => d.AreaId == areaId.Value);

        var total = await q.LongCountAsync();
        var items = await q
            .OrderByDescending(d => d.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(d => new DeviceDto(
                d.Id, d.DeviceCode, d.DeviceName, d.AreaId, d.Area.AreaName,
                d.UploadInterval, d.LastHeartbeatAt, d.OnlineStatus, d.Status))
            .ToListAsync();

        return Ok(ApiResponse<PagedResult<DeviceDto>>.Ok(
            PagedResult<DeviceDto>.Create(items, total, page, pageSize)));
    }

    /// <summary>获取设备下的传感器</summary>
    [HttpGet("{id}/sensors")]
    public async Task<IActionResult> Sensors(long id)
    {
        var sensors = await _db.EnvSensors
            .Include(s => s.DataType)
            .Where(s => s.DeviceId == id)
            .Select(s => new SensorDto(
                s.Id, s.SensorCode, s.SensorName, s.DeviceId,
                s.DataTypeId, s.DataType.TypeName, s.DataType.Unit,
                s.OffsetValue, s.Status))
            .ToListAsync();

        return Ok(ApiResponse<List<SensorDto>>.Ok(sensors));
    }
}

public record HeartbeatRequest(string DeviceCode);

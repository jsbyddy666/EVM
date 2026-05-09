using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Core.Entities;
using EvmMonitor.Infrastructure.Data;

namespace EvmMonitor.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class AreasController : ControllerBase
{
    private readonly EvmDbContext _db;

    public AreasController(EvmDbContext db)
    {
        _db = db;
    }

    /// <summary>获取区域树形列表</summary>
    [HttpGet]
    public async Task<IActionResult> GetTree()
    {
        var all = await _db.EnvAreas
            .OrderBy(a => a.SortOrder)
            .ToListAsync();

        var roots = all.Where(a => a.ParentId == null)
            .Select(a => BuildTree(a, all))
            .ToList();

        return Ok(ApiResponse<List<AreaTreeDto>>.Ok(roots));
    }

    private AreaTreeDto BuildTree(EnvArea node, List<EnvArea> all)
    {
        var children = all.Where(a => a.ParentId == node.Id)
            .Select(a => BuildTree(a, all)).ToList();

        return new AreaTreeDto(
            node.Id, node.AreaCode, node.AreaName,
            node.ParentId, node.Level, children);
    }

    /// <summary>新增区域</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AreaCreateRequest req)
    {
        if (await _db.EnvAreas.AnyAsync(a => a.AreaCode == req.AreaCode))
            return BadRequest(ApiResponse.Fail(400, "区域编码已存在"));

        var parent = req.ParentId.HasValue
            ? await _db.EnvAreas.FindAsync(req.ParentId.Value)
            : null;

        var area = new EnvArea
        {
            AreaCode = req.AreaCode,
            AreaName = req.AreaName,
            ParentId = req.ParentId,
            Level = (sbyte)((parent?.Level ?? 0) + 1),
            Path = parent != null ? $"{parent.Path}{parent.Id}/" : "/",
            SortOrder = req.SortOrder,
            Description = req.Description,
        };

        _db.EnvAreas.Add(area);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<AreaDto>.Ok(new AreaDto(
            area.Id, area.AreaCode, area.AreaName, area.ParentId,
            area.Level, area.Path, area.SortOrder, area.Description)));
    }

    /// <summary>删除区域</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var area = await _db.EnvAreas.FindAsync(id);
        if (area == null) return NotFound(ApiResponse.Fail(404, "区域不存在"));

        area.IsDeleted = 1;
        await _db.SaveChangesAsync();
        return Ok(ApiResponse.Ok("删除成功"));
    }
}

public record AreaCreateRequest(
    string AreaCode, string AreaName, int? ParentId,
    int SortOrder = 0, string? Description = null);

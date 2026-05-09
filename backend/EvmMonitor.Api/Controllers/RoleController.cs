using Microsoft.AspNetCore.Mvc;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Application.Services;

namespace EvmMonitor.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class RoleController : ControllerBase
{
    private readonly RoleService _service;

    public RoleController(RoleService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetList(
        [FromQuery] string? keyword,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _service.GetListAsync(keyword, page, pageSize);
        return Ok(ApiResponse<PagedResult<RoleDto>>.Ok(result));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(long id)
    {
        var role = await _service.GetByIdAsync(id);
        if (role == null) return NotFound(ApiResponse.Fail(404, "角色不存在"));
        return Ok(ApiResponse<RoleDto>.Ok(role));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRoleRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.RoleCode) || string.IsNullOrWhiteSpace(req.RoleName))
            return BadRequest(ApiResponse.Fail(400, "角色代码和名称不能为空"));

        var role = await _service.CreateAsync(req);
        return Ok(ApiResponse<RoleDto>.Ok(role, "角色创建成功"));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateRoleRequest req)
    {
        var role = await _service.UpdateAsync(id, req);
        if (role == null) return NotFound(ApiResponse.Fail(404, "角色不存在"));
        return Ok(ApiResponse<RoleDto>.Ok(role, "角色更新成功"));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        try
        {
            var ok = await _service.DeleteAsync(id);
            if (!ok) return NotFound(ApiResponse.Fail(404, "角色不存在"));
            return Ok(ApiResponse.Ok("角色删除成功"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(400, ex.Message));
        }
    }
}

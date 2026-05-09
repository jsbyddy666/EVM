using Microsoft.AspNetCore.Mvc;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Application.Services;

namespace EvmMonitor.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class UserController : ControllerBase
{
    private readonly UserService _service;

    public UserController(UserService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetList(
        [FromQuery] string? keyword,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _service.GetListAsync(keyword, page, pageSize);
        return Ok(ApiResponse<PagedResult<UserDto>>.Ok(result));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(long id)
    {
        var user = await _service.GetByIdAsync(id);
        if (user == null) return NotFound(ApiResponse.Fail(404, "用户不存在"));
        return Ok(ApiResponse<UserDto>.Ok(user));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(ApiResponse.Fail(400, "用户名和密码不能为空"));

        var user = await _service.CreateAsync(req);
        return Ok(ApiResponse<UserDto>.Ok(user, "用户创建成功"));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateUserRequest req)
    {
        var user = await _service.UpdateAsync(id, req);
        if (user == null) return NotFound(ApiResponse.Fail(404, "用户不存在"));
        return Ok(ApiResponse<UserDto>.Ok(user, "用户更新成功"));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var ok = await _service.DeleteAsync(id);
        if (!ok) return NotFound(ApiResponse.Fail(404, "用户不存在"));
        return Ok(ApiResponse.Ok("用户删除成功"));
    }

    /// <summary>获取所有角色（下拉框用）</summary>
    [HttpGet("roles")]
    public async Task<IActionResult> GetAllRoles()
    {
        var roles = await _service.GetAllRolesAsync();
        return Ok(ApiResponse<List<RoleSimpleDto>>.Ok(roles));
    }
}

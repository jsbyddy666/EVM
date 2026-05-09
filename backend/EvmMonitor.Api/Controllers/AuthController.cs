using Microsoft.AspNetCore.Mvc;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Application.Services;

namespace EvmMonitor.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    /// <summary>用户登录</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var result = await _authService.LoginAsync(req);
        if (result == null)
            return Unauthorized(ApiResponse.Fail(401, "用户名或密码错误"));
        return Ok(ApiResponse<LoginResponse>.Ok(result));
    }
}

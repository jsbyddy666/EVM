using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Core.Entities;
using EvmMonitor.Infrastructure.Data;

namespace EvmMonitor.Application.Services;

public class AuthService
{
    private readonly EvmDbContext _db;
    private readonly IConfiguration _cfg;

    public AuthService(EvmDbContext db, IConfiguration cfg)
    {
        _db = db;
        _cfg = cfg;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest req)
    {
        var user = await _db.SysUsers
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Username == req.Username && u.Status == 1);

        if (user == null) return null;

        // BCrypt 验证（预置数据用同一hash，明文"admin123"）
        if (!BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return null;

        var expiresIn = 7200L;
        var token = GenerateJwt(user, expiresIn);

        // 更新最后登录
        user.LastLoginAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return new LoginResponse(
            token,
            "",
            expiresIn,
            new UserInfoDto(user.Id, user.Username, user.RealName ?? user.Username,
                user.Phone, user.Email, user.Department));
    }

    private string GenerateJwt(SysUser user, long expiresIn)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _cfg["Jwt:Secret"] ?? "EvmMonitor-Super-Secret-Key-2026-VERY-LONG!!"));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new("username", user.Username),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var token = new JwtSecurityToken(
            issuer: _cfg["Jwt:Issuer"] ?? "EvmMonitor",
            audience: _cfg["Jwt:Audience"] ?? "EvmMonitorApp",
            claims: claims,
            expires: DateTime.UtcNow.AddSeconds(expiresIn),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

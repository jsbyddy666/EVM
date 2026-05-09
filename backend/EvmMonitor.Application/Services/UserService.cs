using Microsoft.EntityFrameworkCore;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Core.Entities;
using EvmMonitor.Infrastructure.Data;

namespace EvmMonitor.Application.Services;

public class UserService
{
    private readonly EvmDbContext _db;

    public UserService(EvmDbContext db) => _db = db;

    public async Task<PagedResult<UserDto>> GetListAsync(
        string? keyword, int page = 1, int pageSize = 20)
    {
        var q = _db.SysUsers
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
            q = q.Where(u =>
                u.Username.Contains(keyword) ||
                (u.RealName != null && u.RealName.Contains(keyword)) ||
                (u.Phone != null && u.Phone.Contains(keyword)));

        var total = await q.LongCountAsync();
        var items = await q
            .OrderByDescending(u => u.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new UserDto(
                u.Id, u.Username, u.RealName, u.Phone, u.Email,
                u.Department, u.Status, u.LastLoginAt, u.CreatedAt,
                u.UserRoles.Select(ur => new RoleSimpleDto(
                    ur.Role.Id, ur.Role.RoleCode, ur.Role.RoleName, ur.Role.AlarmLevel)).ToList()))
            .ToListAsync();

        return PagedResult<UserDto>.Create(items, total, page, pageSize);
    }

    public async Task<UserDto?> GetByIdAsync(long id)
    {
        var u = await _db.SysUsers
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (u == null) return null;
        return new UserDto(
            u.Id, u.Username, u.RealName, u.Phone, u.Email, u.Department,
            u.Status, u.LastLoginAt, u.CreatedAt,
            u.UserRoles.Select(ur => new RoleSimpleDto(
                ur.Role.Id, ur.Role.RoleCode, ur.Role.RoleName, ur.Role.AlarmLevel)).ToList());
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest req)
    {
        var user = new SysUser
        {
            Username = req.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            RealName = req.RealName,
            Phone = req.Phone,
            Email = req.Email,
            Department = req.Department,
            Status = req.Status,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now,
        };

        _db.SysUsers.Add(user);
        await _db.SaveChangesAsync();

        // 关联角色
        if (req.RoleIds?.Any() == true)
        {
            foreach (var rid in req.RoleIds)
                _db.SysUserRoles.Add(new SysUserRole { UserId = user.Id, RoleId = rid, CreatedAt = DateTime.Now });
            await _db.SaveChangesAsync();
        }

        return (await GetByIdAsync(user.Id))!;
    }

    public async Task<UserDto?> UpdateAsync(long id, UpdateUserRequest req)
    {
        var user = await _db.SysUsers.FindAsync(id);
        if (user == null) return null;

        if (req.RealName != null) user.RealName = req.RealName;
        if (req.Phone != null) user.Phone = req.Phone;
        if (req.Email != null) user.Email = req.Email;
        if (req.Department != null) user.Department = req.Department;
        user.Status = req.Status;
        user.UpdatedAt = DateTime.Now;

        if (!string.IsNullOrWhiteSpace(req.Password))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password);

        // 重新关联角色
        if (req.RoleIds != null)
        {
            var old = await _db.SysUserRoles.Where(x => x.UserId == id).ToListAsync();
            _db.SysUserRoles.RemoveRange(old);
            foreach (var rid in req.RoleIds)
                _db.SysUserRoles.Add(new SysUserRole { UserId = id, RoleId = rid, CreatedAt = DateTime.Now });
        }

        await _db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(long id)
    {
        var user = await _db.SysUsers.FindAsync(id);
        if (user == null) return false;
        user.IsDeleted = 1;
        user.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<RoleSimpleDto>> GetAllRolesAsync()
    {
        return await _db.SysRoles
            .Where(r => r.IsDeleted == 0)
            .Select(r => new RoleSimpleDto(r.Id, r.RoleCode, r.RoleName, r.AlarmLevel))
            .ToListAsync();
    }
}

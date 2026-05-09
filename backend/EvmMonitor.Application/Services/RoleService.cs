using Microsoft.EntityFrameworkCore;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Core.Entities;
using EvmMonitor.Infrastructure.Data;

namespace EvmMonitor.Application.Services;

public class RoleService
{
    private readonly EvmDbContext _db;

    public RoleService(EvmDbContext db) => _db = db;

    public async Task<PagedResult<RoleDto>> GetListAsync(
        string? keyword, int page = 1, int pageSize = 20)
    {
        var q = _db.SysRoles.AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
            q = q.Where(r =>
                r.RoleCode.Contains(keyword) ||
                r.RoleName.Contains(keyword));

        var total = await q.LongCountAsync();
        var items = await q
            .OrderByDescending(r => r.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new RoleDto(
                r.Id, r.RoleCode, r.RoleName, r.Description,
                r.AlarmLevel, r.IsDeleted, r.CreatedAt, r.UpdatedAt))
            .ToListAsync();

        return PagedResult<RoleDto>.Create(items, total, page, pageSize);
    }

    public async Task<RoleDto?> GetByIdAsync(long id)
    {
        var r = await _db.SysRoles.FindAsync(id);
        if (r == null) return null;
        return new RoleDto(r.Id, r.RoleCode, r.RoleName, r.Description,
            r.AlarmLevel, r.IsDeleted, r.CreatedAt, r.UpdatedAt);
    }

    public async Task<RoleDto> CreateAsync(CreateRoleRequest req)
    {
        var role = new SysRole
        {
            RoleCode = req.RoleCode,
            RoleName = req.RoleName,
            Description = req.Description,
            AlarmLevel = req.AlarmLevel,
            IsDeleted = 0,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now,
        };
        _db.SysRoles.Add(role);
        await _db.SaveChangesAsync();
        return new RoleDto(role.Id, role.RoleCode, role.RoleName, role.Description,
            role.AlarmLevel, role.IsDeleted, role.CreatedAt, role.UpdatedAt);
    }

    public async Task<RoleDto?> UpdateAsync(long id, UpdateRoleRequest req)
    {
        var role = await _db.SysRoles.FindAsync(id);
        if (role == null) return null;
        role.RoleName = req.RoleName;
        role.Description = req.Description;
        role.AlarmLevel = req.AlarmLevel;
        role.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return new RoleDto(role.Id, role.RoleCode, role.RoleName, role.Description,
            role.AlarmLevel, role.IsDeleted, role.CreatedAt, role.UpdatedAt);
    }

    public async Task<bool> DeleteAsync(long id)
    {
        var role = await _db.SysRoles.FindAsync(id);
        if (role == null) return false;

        // 检查是否有用户关联
        var hasUsers = await _db.SysUserRoles.AnyAsync(x => x.RoleId == id);
        if (hasUsers)
            throw new InvalidOperationException("该角色下存在关联用户，无法删除");

        role.IsDeleted = 1;
        role.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return true;
    }
}

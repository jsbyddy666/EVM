namespace EvmMonitor.Core.Entities;

public class SysRole
{
    public long Id { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public sbyte AlarmLevel { get; set; } = 0;
    public sbyte IsDeleted { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ICollection<SysUserRole> UserRoles { get; set; } = new List<SysUserRole>();
}

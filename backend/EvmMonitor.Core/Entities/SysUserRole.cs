namespace EvmMonitor.Core.Entities;

public class SysUserRole
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long RoleId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public SysUser User { get; set; } = null!;
    public SysRole Role { get; set; } = null!;
}

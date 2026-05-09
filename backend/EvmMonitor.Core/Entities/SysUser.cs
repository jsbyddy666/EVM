namespace EvmMonitor.Core.Entities;

public class SysUser
{
    public long Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? RealName { get; set; }
    public string? Phone { get; set; }
    public string? WechatOpenid { get; set; }
    public string? Email { get; set; }
    public string? Department { get; set; }
    public sbyte Status { get; set; } = 1;
    public DateTime? LastLoginAt { get; set; }
    public sbyte IsDeleted { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ICollection<SysUserRole> UserRoles { get; set; } = new List<SysUserRole>();
}

namespace EvmMonitor.Core.Entities;

public class EnvArea
{
    public int Id { get; set; }
    public string AreaCode { get; set; } = string.Empty;
    public string AreaName { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public sbyte Level { get; set; } = 1;
    public string? Path { get; set; }
    public int SortOrder { get; set; } = 0;
    public string? Description { get; set; }
    public sbyte IsDeleted { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public EnvArea? Parent { get; set; }
    public ICollection<EnvArea> Children { get; set; } = new List<EnvArea>();
    public ICollection<EnvDevice> Devices { get; set; } = new List<EnvDevice>();
}

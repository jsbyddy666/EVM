namespace EvmMonitor.Core.Entities;

public class EnvDevice
{
    public long Id { get; set; }
    public string DeviceCode { get; set; } = string.Empty;
    public string DeviceSecret { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public int AreaId { get; set; }
    public string? Description { get; set; }
    public int UploadInterval { get; set; } = 60;
    public DateTime? LastHeartbeatAt { get; set; }
    public sbyte OnlineStatus { get; set; } = 0;
    public sbyte Status { get; set; } = 1;
    public sbyte IsDeleted { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public EnvArea Area { get; set; } = null!;
    public ICollection<EnvSensor> Sensors { get; set; } = new List<EnvSensor>();
}

namespace EvmMonitor.Core.Entities;

public class EnvSensor
{
    public long Id { get; set; }
    public string SensorCode { get; set; } = string.Empty;
    public string SensorName { get; set; } = string.Empty;
    public long DeviceId { get; set; }
    public int DataTypeId { get; set; }
    public decimal OffsetValue { get; set; } = 0;
    public string? Description { get; set; }
    public sbyte Status { get; set; } = 1;
    public sbyte IsDeleted { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public EnvDevice Device { get; set; } = null!;
    public EnvDataType DataType { get; set; } = null!;
}

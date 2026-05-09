namespace EvmMonitor.Core.Entities;

/// <summary>
/// 环境采集数据 - 时序核心表
/// </summary>
public class EnvCollectData
{
    public long Id { get; set; }
    public long DeviceId { get; set; }
    public long SensorId { get; set; }
    public int AreaId { get; set; }
    public int DataTypeId { get; set; }
    public decimal RawValue { get; set; }
    public decimal CalValue { get; set; }
    public DateTime CollectedAt { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.Now;
    public sbyte IsAlarm { get; set; } = 0;
}

namespace EvmMonitor.Core.Entities;

public class EnvAlarm
{
    public long Id { get; set; }
    public long SensorId { get; set; }
    public long DeviceId { get; set; }
    public int AreaId { get; set; }
    public int DataTypeId { get; set; }
    public decimal AlarmValue { get; set; }
    public sbyte AlarmType { get; set; }
    public decimal? UpperLimit { get; set; }
    public decimal? LowerLimit { get; set; }
    public sbyte AlarmLevel { get; set; } = 1;
    public sbyte Status { get; set; } = 0; // 0未处理 1已确认 2已处理 3已关闭
    public DateTime AlarmAt { get; set; }
    public DateTime? LastNotifyAt { get; set; }
    public DateTime? NextEscalateAt { get; set; }
    public long? HandlerUserId { get; set; }
    public DateTime? HandledAt { get; set; }
    public string? HandleRemark { get; set; }
    public sbyte IsDeleted { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public static class AlarmStatus
{
    public const sbyte Untreated = 0;
    public const sbyte Confirmed = 1;
    public const sbyte Handled = 2;
    public const sbyte Closed = 3;
}

public static class AlarmType
{
    public const sbyte Upper = 1; // 超上限
    public const sbyte Lower = 2; // 超下限
}

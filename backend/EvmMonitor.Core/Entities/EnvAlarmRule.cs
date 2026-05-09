namespace EvmMonitor.Core.Entities;

public class EnvAlarmRule
{
    public int Id { get; set; }
    public int DataTypeId { get; set; }
    public int? AreaId { get; set; }
    public decimal? UpperLimit { get; set; }
    public decimal? LowerLimit { get; set; }
    public sbyte TriggerCount { get; set; } = 1;
    public int EscalateMinutes { get; set; } = 30;
    public sbyte MaxLevel { get; set; } = 3;
    public sbyte IsEnabled { get; set; } = 1;
    public sbyte IsDeleted { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public EnvDataType DataType { get; set; } = null!;
    public EnvArea? Area { get; set; }
}

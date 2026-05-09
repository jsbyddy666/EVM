namespace EvmMonitor.Core.Entities;

public class EnvDataType
{
    public int Id { get; set; }
    public string TypeCode { get; set; } = string.Empty;
    public string TypeName { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public sbyte DecimalPlaces { get; set; } = 2;
    public string? Description { get; set; }
    public sbyte IsDeleted { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ICollection<EnvSensor> Sensors { get; set; } = new List<EnvSensor>();
    public ICollection<EnvAlarmRule> AlarmRules { get; set; } = new List<EnvAlarmRule>();
}

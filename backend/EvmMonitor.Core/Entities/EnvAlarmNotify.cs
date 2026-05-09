namespace EvmMonitor.Core.Entities;

public class EnvAlarmNotify
{
    public long Id { get; set; }
    public long AlarmId { get; set; }
    public long UserId { get; set; }
    public sbyte NotifyLevel { get; set; }
    public sbyte NotifyType { get; set; } // 1短信 2微信 3企微
    public sbyte NotifyStatus { get; set; } = 0; // 0发送中 1成功 2失败
    public DateTime NotifyAt { get; set; } = DateTime.Now;
    public string? FailReason { get; set; }

    public EnvAlarm Alarm { get; set; } = null!;
    public SysUser User { get; set; } = null!;
}

public static class NotifyType
{
    public const sbyte Sms = 1;
    public const sbyte Wechat = 2;
    public const sbyte QyWechat = 3;
}

public static class NotifyStatus
{
    public const sbyte Sending = 0;
    public const sbyte Success = 1;
    public const sbyte Failed = 2;
}

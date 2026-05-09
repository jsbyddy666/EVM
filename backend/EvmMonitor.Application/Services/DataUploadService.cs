using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Core.Entities;
using EvmMonitor.Infrastructure.Data;

namespace EvmMonitor.Application.Services;

public class DataUploadService
{
    private readonly EvmDbContext _db;
    private readonly ILogger<DataUploadService> _logger;

    public DataUploadService(EvmDbContext db, ILogger<DataUploadService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// 验证设备签名（HMAC-SHA256）
    /// </summary>
    public async Task<bool> ValidateDeviceAsync(string deviceCode, string sign, long timestamp)
    {
        // 5分钟内有效，防止重放
        if (Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - timestamp) > 300) return false;

        var device = await _db.EnvDevices
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.DeviceCode == deviceCode && d.Status == 1);

        if (device == null) return false;

        var payload = $"{deviceCode}{timestamp}";
        var expectedSign = Convert.ToHexString(
            HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(device.DeviceSecret),
                Encoding.UTF8.GetBytes(payload))).ToLower();

        return expectedSign == sign.ToLower();
    }

    /// <summary>
    /// 批量上传传感器数据
    /// </summary>
    public async Task<DataUploadResponse> UploadAsync(DataUploadRequest req)
    {
        var errors = new List<string>();
        var successCount = 0;

        var device = await _db.EnvDevices
            .Include(d => d.Sensors).ThenInclude(s => s.DataType)
            .Include(d => d.Area)
            .FirstOrDefaultAsync(d => d.DeviceCode == req.DeviceCode && d.Status == 1);

        if (device == null)
            return new DataUploadResponse(0, req.Records.Count, new List<string> { "设备不存在或已禁用" });

        // 预加载传感器映射
        var sensorCodes = req.Records.Select(r => r.SensorCode).ToList();
        var sensors = await _db.EnvSensors
            .Include(s => s.DataType)
            .Where(s => sensorCodes.Contains(s.SensorCode))
            .ToDictionaryAsync(s => s.SensorCode);

        var dataItems = new List<EnvCollectData>();

        foreach (var record in req.Records)
        {
            if (!sensors.TryGetValue(record.SensorCode, out var sensor))
            {
                errors.Add($"传感器 {record.SensorCode} 不存在");
                continue;
            }

            if (!DateTime.TryParse(record.CollectedAt, out var collectedAt))
            {
                errors.Add($"传感器 {record.SensorCode} 时间格式错误: {record.CollectedAt}");
                continue;
            }

            // 计算校准值
            var calValue = record.Value + sensor.OffsetValue;

            // 检查报警规则
            var isAlarm = await CheckAlarmAsync(sensor, calValue, device);

            dataItems.Add(new EnvCollectData
            {
                DeviceId = device.Id,
                SensorId = sensor.Id,
                AreaId = device.AreaId,
                DataTypeId = sensor.DataTypeId,
                RawValue = record.Value,
                CalValue = calValue,
                CollectedAt = collectedAt,
                ReceivedAt = DateTime.Now,
                IsAlarm = isAlarm ? (sbyte)1 : (sbyte)0,
            });
        }

        if (dataItems.Count > 0)
        {
            _db.EnvCollectData.AddRange(dataItems);
            await _db.SaveChangesAsync();
            successCount = dataItems.Count;
        }

        _logger.LogInformation("设备 {DeviceCode} 上报 {Count} 条数据", req.DeviceCode, successCount);
        return new DataUploadResponse(successCount, req.Records.Count, errors);
    }

    private async Task<bool> CheckAlarmAsync(EnvSensor sensor, decimal calValue, EnvDevice device)
    {
        // 查全局规则 + 区域规则（区域优先）
        var rule = await _db.EnvAlarmRules
            .Where(r => r.DataTypeId == sensor.DataTypeId && r.IsEnabled == 1 && r.IsDeleted == 0)
            .Where(r => r.AreaId == null || r.AreaId == device.AreaId)
            .OrderByDescending(r => r.AreaId != null) // AreaId 不为 null 排前面
            .FirstOrDefaultAsync();

        if (rule == null) return false;

        bool isAlarm = false;
        sbyte alarmType = 0;

        if (rule.UpperLimit.HasValue && calValue > rule.UpperLimit.Value)
        {
            isAlarm = true;
            alarmType = AlarmType.Upper;
        }
        else if (rule.LowerLimit.HasValue && calValue < rule.LowerLimit.Value)
        {
            isAlarm = true;
            alarmType = AlarmType.Lower;
        }

        if (isAlarm)
        {
            // 触发报警
            await CreateAlarmAsync(sensor, device, calValue, rule, alarmType);
        }

        return isAlarm;
    }

    private async Task CreateAlarmAsync(EnvSensor sensor, EnvDevice device, decimal calValue, EnvAlarmRule rule, sbyte alarmType)
    {
        // 检查是否已有未处理的同类报警（避免重复）
        var existing = await _db.EnvAlarms
            .AnyAsync(a => a.SensorId == sensor.Id
                && a.Status == 0
                && a.AlarmType == alarmType
                && a.CreatedAt > DateTime.Now.AddMinutes(-30));

        if (existing) return;

        var alarm = new EnvAlarm
        {
            SensorId = sensor.Id,
            DeviceId = device.Id,
            AreaId = device.AreaId,
            DataTypeId = sensor.DataTypeId,
            AlarmValue = calValue,
            AlarmType = alarmType,
            UpperLimit = rule.UpperLimit,
            LowerLimit = rule.LowerLimit,
            AlarmLevel = 1,
            Status = AlarmStatus.Untreated,
            AlarmAt = DateTime.Now,
            LastNotifyAt = DateTime.Now,
            NextEscalateAt = DateTime.Now.AddMinutes(rule.EscalateMinutes),
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now,
        };

        _db.EnvAlarms.Add(alarm);
        await _db.SaveChangesAsync();

        _logger.LogWarning("报警触发！传感器 {SensorCode} 类型={AlarmType} 值={Value}",
            sensor.SensorCode, alarmType == 1 ? "超上限" : "超下限", calValue);

        // TODO: 异步推送通知（可接入 RabbitMQ 消费者）
        _ = NotifyAlarmAsync(alarm.Id, 1);
    }

    private async Task NotifyAlarmAsync(long alarmId, sbyte level)
    {
        try
        {
            // 查找该级别对应的报警接收角色下的所有用户
            var users = await _db.SysUserRoles
                .Include(ur => ur.User)
                .Include(ur => ur.Role)
                .Where(ur => ur.Role.AlarmLevel == level && ur.User.Status == 1 && ur.User.IsDeleted == 0)
                .Select(ur => ur.User)
                .ToListAsync();

            var notifies = users.Select(u => new EnvAlarmNotify
            {
                AlarmId = alarmId,
                UserId = u.Id,
                NotifyLevel = level,
                NotifyType = !string.IsNullOrEmpty(u.WechatOpenid) ? NotifyType.Wechat : NotifyType.Sms,
                NotifyStatus = NotifyStatus.Success,
                NotifyAt = DateTime.Now,
            }).ToList();

            if (notifies.Count > 0)
            {
                _db.EnvAlarmNotifies.AddRange(notifies);
                await _db.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "推送报警通知失败 alarmId={AlarmId}", alarmId);
        }
    }

    /// <summary>
    /// 设备心跳
    /// </summary>
    public async Task HeartbeatAsync(string deviceCode)
    {
        var device = await _db.EnvDevices
            .FirstOrDefaultAsync(d => d.DeviceCode == deviceCode);
        if (device != null)
        {
            device.LastHeartbeatAt = DateTime.Now;
            device.OnlineStatus = 1;
            await _db.SaveChangesAsync();
        }
    }
}

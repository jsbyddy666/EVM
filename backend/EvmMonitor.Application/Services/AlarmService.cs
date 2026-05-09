using Microsoft.EntityFrameworkCore;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Core.Entities;
using EvmMonitor.Infrastructure.Data;

namespace EvmMonitor.Application.Services;

public class AlarmService
{
    private readonly EvmDbContext _db;

    public AlarmService(EvmDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// 分页查询报警记录
    /// </summary>
    public async Task<PagedResult<AlarmDto>> QueryAsync(
        int? areaId, int? dataTypeId, sbyte? status,
        DateTime? startTime, DateTime? endTime, int page, int pageSize)
    {
        var q = _db.EnvAlarms.AsQueryable();

        if (areaId.HasValue) q = q.Where(a => a.AreaId == areaId.Value);
        if (dataTypeId.HasValue) q = q.Where(a => a.DataTypeId == dataTypeId.Value);
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        if (startTime.HasValue) q = q.Where(a => a.AlarmAt >= startTime.Value);
        if (endTime.HasValue) q = q.Where(a => a.AlarmAt <= endTime.Value);

        var total = await q.LongCountAsync();

        var items = await q
            .OrderByDescending(a => a.AlarmAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new AlarmDto(
                a.Id,
                a.SensorId,
                _db.EnvSensors.IgnoreQueryFilters().Where(s => s.Id == a.SensorId).Select(s => s.SensorName).FirstOrDefault(),
                a.DeviceId,
                _db.EnvDevices.IgnoreQueryFilters().Where(d => d.Id == a.DeviceId).Select(d => d.DeviceName).FirstOrDefault(),
                a.AreaId,
                _db.EnvAreas.IgnoreQueryFilters().Where(ar => ar.Id == a.AreaId).Select(ar => ar.AreaName).FirstOrDefault(),
                a.DataTypeId,
                _db.EnvDataTypes.IgnoreQueryFilters().Where(dt => dt.Id == a.DataTypeId).Select(dt => dt.TypeName).FirstOrDefault(),
                a.AlarmValue,
                a.AlarmType,
                a.UpperLimit,
                a.LowerLimit,
                a.AlarmLevel,
                a.Status,
                a.AlarmAt,
                a.LastNotifyAt,
                a.NextEscalateAt,
                a.HandlerUserId,
                a.HandlerUserId.HasValue
                    ? _db.SysUsers.IgnoreQueryFilters().Where(u => u.Id == a.HandlerUserId).Select(u => u.RealName ?? u.Username).FirstOrDefault()
                    : null,
                a.HandledAt,
                a.HandleRemark))
            .ToListAsync();

        return PagedResult<AlarmDto>.Create(items, total, page, pageSize);
    }

    /// <summary>
    /// 处理报警（确认/处理/关闭）
    /// </summary>
    public async Task<bool> HandleAsync(long alarmId, long userId, sbyte newStatus, string? remark)
    {
        var alarm = await _db.EnvAlarms.FindAsync(alarmId);
        if (alarm == null || alarm.IsDeleted == 1) return false;

        alarm.Status = newStatus;
        alarm.HandlerUserId = userId;
        alarm.HandledAt = DateTime.Now;
        alarm.HandleRemark = remark;
        alarm.UpdatedAt = DateTime.Now;

        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// 报警升级定时任务（由后台服务调用）
    /// </summary>
    public async Task EscalateAlarmsAsync()
    {
        var overdue = await _db.EnvAlarms
            .Where(a => a.Status == 0
                && a.NextEscalateAt != null
                && a.NextEscalateAt <= DateTime.Now)
            .Include(a => a).ToListAsync();

        foreach (var alarm in overdue)
        {
            var rule = await _db.EnvAlarmRules
                .Where(r => r.DataTypeId == alarm.DataTypeId && r.IsEnabled == 1)
                .Where(r => r.AreaId == null || r.AreaId == alarm.AreaId)
                .OrderByDescending(r => r.AreaId != null)
                .FirstOrDefaultAsync();

            if (rule == null) continue;

            if (alarm.AlarmLevel >= rule.MaxLevel) continue; // 已达最高级，不再升级

            alarm.AlarmLevel++;
            alarm.LastNotifyAt = DateTime.Now;
            alarm.NextEscalateAt = DateTime.Now.AddMinutes(rule.EscalateMinutes);
            alarm.UpdatedAt = DateTime.Now;

            await _db.SaveChangesAsync();

            // 通知该级别用户
            await NotifyLevelAsync(alarm.Id, alarm.AlarmLevel);
        }
    }

    private async Task NotifyLevelAsync(long alarmId, sbyte level)
    {
        var users = await _db.SysUserRoles
            .Include(ur => ur.User)
            .Where(ur => ur.Role.AlarmLevel == level && ur.User.Status == 1)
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
        });

        _db.EnvAlarmNotifies.AddRange(notifies);
        await _db.SaveChangesAsync();
    }
}

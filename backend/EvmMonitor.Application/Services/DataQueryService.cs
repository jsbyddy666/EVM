using Microsoft.EntityFrameworkCore;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Infrastructure.Data;

namespace EvmMonitor.Application.Services;

public class DataQueryService
{
    private readonly EvmDbContext _db;

    public DataQueryService(EvmDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// 历史数据查询（分页）
    /// </summary>
    public async Task<PagedResult<DataItemDto>> QueryHistoryAsync(DataQueryRequest req)
    {
        var q = _db.EnvCollectData.AsQueryable();

        if (req.AreaId.HasValue) q = q.Where(d => d.AreaId == req.AreaId.Value);
        if (req.DeviceId.HasValue) q = q.Where(d => d.DeviceId == req.DeviceId.Value);
        if (req.SensorId.HasValue) q = q.Where(d => d.SensorId == req.SensorId.Value);
        if (req.DataTypeId.HasValue) q = q.Where(d => d.DataTypeId == req.DataTypeId.Value);
        q = q.Where(d => d.CollectedAt >= req.StartTime && d.CollectedAt <= req.EndTime);

        var total = await q.LongCountAsync();

        var items = await q
            .OrderByDescending(d => d.CollectedAt)
            .Skip((req.Page - 1) * req.PageSize).Take(req.PageSize)
            .Select(d => new DataItemDto(
                d.Id,
                d.DeviceId,
                _db.EnvDevices.IgnoreQueryFilters().Where(dev => dev.Id == d.DeviceId).Select(dev => dev.DeviceName).FirstOrDefault()!,
                d.SensorId,
                _db.EnvSensors.IgnoreQueryFilters().Where(s => s.Id == d.SensorId).Select(s => s.SensorName).FirstOrDefault()!,
                d.AreaId,
                _db.EnvAreas.IgnoreQueryFilters().Where(a => a.Id == d.AreaId).Select(a => a.AreaName).FirstOrDefault()!,
                d.DataTypeId,
                _db.EnvDataTypes.IgnoreQueryFilters().Where(dt => dt.Id == d.DataTypeId).Select(dt => dt.TypeName).FirstOrDefault()!,
                _db.EnvDataTypes.IgnoreQueryFilters().Where(dt => dt.Id == d.DataTypeId).Select(dt => dt.Unit).FirstOrDefault(),
                d.RawValue,
                d.CalValue,
                d.CollectedAt,
                d.ReceivedAt,
                d.IsAlarm))
            .ToListAsync();

        return PagedResult<DataItemDto>.Create(items, total, req.Page, req.PageSize);
    }

    /// <summary>
    /// 统计数据（按时间/空间/类型维度）
    /// </summary>
    public async Task<StatisticsDto> StatisticsAsync(DataQueryRequest req)
    {
        var q = _db.EnvCollectData.AsQueryable();

        if (req.AreaId.HasValue) q = q.Where(d => d.AreaId == req.AreaId.Value);
        if (req.DeviceId.HasValue) q = q.Where(d => d.DeviceId == req.DeviceId.Value);
        if (req.SensorId.HasValue) q = q.Where(d => d.SensorId == req.SensorId.Value);
        if (req.DataTypeId.HasValue) q = q.Where(d => d.DataTypeId == req.DataTypeId.Value);
        q = q.Where(d => d.CollectedAt >= req.StartTime && d.CollectedAt <= req.EndTime);

        var data = await q.ToListAsync();
        if (data.Count == 0)
            return new StatisticsDto(0, 0, 0, 0, 0, 0);

        var values = data.Select(d => d.CalValue).ToList();
        var overLimitCount = data.Count(d => d.IsAlarm == 1);

        return new StatisticsDto(
            values.Min(),
            values.Max(),
            Math.Round(values.Average(), 4),
            data.Count,
            overLimitCount,
            (decimal)Math.Round(overLimitCount * 100.0 / data.Count, 2));
    }
}

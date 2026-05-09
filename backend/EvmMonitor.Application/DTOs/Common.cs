namespace EvmMonitor.Application.DTOs;

// ── 统一响应包装 ───────────────────────────────────────────────────
public record ApiResponse<T>(int Code, string Message, T? Data, long Timestamp)
{
    public static ApiResponse<T> Ok(T data, string msg = "操作成功") => new(200, msg, data, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    public static ApiResponse<object> Fail(int code, string msg) => new(code, msg, null!, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
}

public record ApiResponse(int Code, string Message, long Timestamp)
{
    public static ApiResponse Ok(string msg = "操作成功") => new(200, msg, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    public static ApiResponse Fail(int code, string msg) => new(code, msg, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
}

// ── 认证 ───────────────────────────────────────────────────────────
public record LoginRequest(string Username, string Password);
public record LoginResponse(string AccessToken, string RefreshToken, long ExpiresIn, UserInfoDto User);
public record UserInfoDto(long Id, string Username, string RealName, string? Phone, string? Email, string? Department);

// ── 设备数据上报 ──────────────────────────────────────────────────
public record DataUploadRequest(
    string DeviceCode,
    string Sign,
    long Timestamp,
    List<DataRecordDto> Records);

public record DataRecordDto(string SensorCode, decimal Value, string CollectedAt);

public record DataUploadResponse(int SuccessCount, int TotalCount, List<string> Errors);

// ── 区域 ──────────────────────────────────────────────────────────
public record AreaDto(
    int Id, string AreaCode, string AreaName, int? ParentId, sbyte Level,
    string? Path, int SortOrder, string? Description);

public record AreaTreeDto(
    int Id, string AreaCode, string AreaName, int? ParentId, sbyte Level,
    List<AreaTreeDto> Children);

// ── 设备 & 传感器 ─────────────────────────────────────────────────
public record DeviceDto(
    long Id, string DeviceCode, string DeviceName, int AreaId, string? AreaName,
    int UploadInterval, DateTime? LastHeartbeatAt, sbyte OnlineStatus, sbyte Status);

public record SensorDto(
    long Id, string SensorCode, string SensorName, long DeviceId,
    int DataTypeId, string? DataTypeName, string? Unit,
    decimal OffsetValue, sbyte Status);

// ── 报警 ──────────────────────────────────────────────────────────
public record AlarmDto(
    long Id, long SensorId, string? SensorName,
    long DeviceId, string? DeviceName,
    int AreaId, string? AreaName,
    int DataTypeId, string? DataTypeName,
    decimal AlarmValue, sbyte AlarmType,
    decimal? UpperLimit, decimal? LowerLimit,
    sbyte AlarmLevel, sbyte Status, DateTime AlarmAt,
    DateTime? LastNotifyAt, DateTime? NextEscalateAt,
    long? HandlerUserId, string? HandlerName,
    DateTime? HandledAt, string? HandleRemark);

public record AlarmRuleDto(
    int Id, int DataTypeId, string? DataTypeName,
    int? AreaId, string? AreaName,
    decimal? UpperLimit, decimal? LowerLimit,
    sbyte TriggerCount, int EscalateMinutes, sbyte MaxLevel, sbyte IsEnabled);

// ── 数据查询 ──────────────────────────────────────────────────────
public record DataQueryRequest(
    int? AreaId, int? DeviceId, long? SensorId, int? DataTypeId,
    DateTime StartTime, DateTime EndTime, int Page = 1, int PageSize = 100);

public record DataItemDto(
    long Id, long DeviceId, string DeviceName,
    long SensorId, string SensorName,
    int AreaId, string AreaName,
    int DataTypeId, string DataTypeName, string? Unit,
    decimal RawValue, decimal CalValue,
    DateTime CollectedAt, DateTime ReceivedAt, sbyte IsAlarm);

public record StatisticsDto(
    decimal Min, decimal Max, decimal Avg, long Count,
    int OverLimitCount, decimal OverLimitRate);

// ── 分页 ───────────────────────────────────────────────────────────
public record PagedResult<T>(List<T> Items, long Total, int Page, int PageSize, int TotalPages)
{
    public static PagedResult<T> Create(List<T> items, long total, int page, int pageSize) =>
        new(items, total, page, pageSize, (int)Math.Ceiling(total * 1.0 / pageSize));
}

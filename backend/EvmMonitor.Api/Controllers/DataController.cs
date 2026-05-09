using Microsoft.AspNetCore.Mvc;
using EvmMonitor.Application.DTOs;
using EvmMonitor.Application.Services;

namespace EvmMonitor.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class DataController : ControllerBase
{
    private readonly DataUploadService _uploadService;
    private readonly DataQueryService _queryService;
    private readonly ILogger<DataController> _logger;

    public DataController(
        DataUploadService uploadService,
        DataQueryService queryService,
        ILogger<DataController> logger)
    {
        _uploadService = uploadService;
        _queryService = queryService;
        _logger = logger;
    }

    /// <summary>
    /// 批量上传传感器采集数据（设备密钥 HMAC 鉴权）
    /// </summary>
    [HttpPost("upload")]
    public async Task<IActionResult> Upload([FromBody] DataUploadRequest req)
    {
        // 签名验证
        var valid = await _uploadService.ValidateDeviceAsync(req.DeviceCode, req.Sign, req.Timestamp);
        if (!valid)
            return Unauthorized(ApiResponse.Fail(401, "签名验证失败或请求已过期"));

        var result = await _uploadService.UploadAsync(req);
        return Ok(ApiResponse<DataUploadResponse>.Ok(result));
    }

    /// <summary>
    /// 历史数据查询
    /// </summary>
    [HttpGet("history")]
    public async Task<IActionResult> QueryHistory([FromQuery] DataQueryRequest req)
    {
        var result = await _queryService.QueryHistoryAsync(req);
        return Ok(ApiResponse<PagedResult<DataItemDto>>.Ok(result));
    }

    /// <summary>
    /// 统计分析
    /// </summary>
    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics([FromQuery] DataQueryRequest req)
    {
        var result = await _queryService.StatisticsAsync(req);
        return Ok(ApiResponse<StatisticsDto>.Ok(result));
    }
}

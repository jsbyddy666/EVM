using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using EvmMonitor.Application.Services;
using EvmMonitor.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// ── 1. 数据库连接（MySQL） ────────────────────────────────────────
var connStr = builder.Configuration.GetConnectionString("Default")
    ?? "Server=localhost;Database=evm_monitor;User=root;Password=root;CharSet=utf8mb4;";

builder.Services.AddDbContext<EvmDbContext>(options =>
{
    options.UseMySql(connStr, ServerVersion.AutoDetect(connStr),
        mysql =>
        {
            mysql.EnableRetryOnFailure(3);
            mysql.CommandTimeout(30);
        });
});

// ── 2. Application Services ────────────────────────────────────────
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<DataUploadService>();
builder.Services.AddScoped<AlarmService>();
builder.Services.AddScoped<DataQueryService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<RoleService>();

// ── 3. JWT 认证 ────────────────────────────────────────────────────
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? "EvmMonitor-Super-Secret-Key-2026-VERY-LONG!!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "EvmMonitor";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "EvmMonitorApp";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.FromMinutes(5),
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                ctx.Response.StatusCode = 401;
                ctx.Response.ContentType = "application/json";
                return ctx.Response.WriteAsync(
                    "{\"code\":401,\"message\":\"未授权，请先登录\",\"timestamp\":" +
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds() + "}");
            }
        };
    });

builder.Services.AddAuthorization();

// ── 4. CORS ────────────────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

// ── 5. Controllers & Swagger ───────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EMS 环境监测系统 API",
        Version = "v1",
        Description = "环境监测系统 Web API 文档"
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "输入 JWT Token（如：Bearer eyJhbGci...）"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference
                { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

// ── 6. 后台报警升级定时任务 ───────────────────────────────────────
builder.Services.AddHostedService<AlarmEscalationHostedService>();

var app = builder.Build();

// ── 7. 中间件管道 ──────────────────────────────────────────────────
app.UseCors("AllowAll");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "EMS API v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ── 8. 健康检查 ────────────────────────────────────────────────────
app.MapGet("/health", () => Results.Ok(new { status = "ok", time = DateTime.Now }));

// ── 9. 全局异常处理 ────────────────────────────────────────────────
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(
            "{\"code\":500,\"message\":\"服务器内部错误\",\"timestamp\":" +
            DateTimeOffset.UtcNow.ToUnixTimeSeconds() + "}");
    });
});

Console.WriteLine("========================================");
Console.WriteLine("  EMS 环境监测系统 API");
Console.WriteLine($"  启动时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"  Swagger: http://localhost:5000/swagger");
Console.WriteLine("========================================");

app.Run();

// ── 报警升级后台服务 ──────────────────────────────────────────────
public class AlarmEscalationHostedService : BackgroundService
{
    private readonly IServiceProvider _sp;
    private readonly ILogger<AlarmEscalationHostedService> _logger;

    public AlarmEscalationHostedService(IServiceProvider sp, ILogger<AlarmEscalationHostedService> logger)
    {
        _sp = sp;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("报警升级定时任务已启动，每 1 分钟执行一次");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                using var scope = _sp.CreateScope();
                var alarmService = scope.ServiceProvider.GetRequiredService<AlarmService>();
                await alarmService.EscalateAlarmsAsync();
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) { _logger.LogError(ex, "报警升级定时任务执行异常"); }
        }
    }
}

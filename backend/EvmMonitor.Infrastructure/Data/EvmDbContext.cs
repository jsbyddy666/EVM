using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using EvmMonitor.Core.Entities;

namespace EvmMonitor.Infrastructure.Data;

public class EvmDbContext : DbContext
{
    public EvmDbContext(DbContextOptions<EvmDbContext> options) : base(options) { }

    public DbSet<SysUser> SysUsers => Set<SysUser>();
    public DbSet<SysRole> SysRoles => Set<SysRole>();
    public DbSet<SysUserRole> SysUserRoles => Set<SysUserRole>();
    public DbSet<EnvDataType> EnvDataTypes => Set<EnvDataType>();
    public DbSet<EnvArea> EnvAreas => Set<EnvArea>();
    public DbSet<EnvDevice> EnvDevices => Set<EnvDevice>();
    public DbSet<EnvSensor> EnvSensors => Set<EnvSensor>();
    public DbSet<EnvCollectData> EnvCollectData => Set<EnvCollectData>();
    public DbSet<EnvAlarmRule> EnvAlarmRules => Set<EnvAlarmRule>();
    public DbSet<EnvAlarm> EnvAlarms => Set<EnvAlarm>();
    public DbSet<EnvAlarmNotify> EnvAlarmNotifies => Set<EnvAlarmNotify>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── 统一配置：逻辑删除查询过滤器 ────────────────────────
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.ClrType.GetProperty("IsDeleted") != null)
            {
                var param = Expression.Parameter(entityType.ClrType, "e");
                var prop = Expression.Property(param, "IsDeleted");
                var falseExpr = Expression.Constant((sbyte)0);
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(
                    Expression.Lambda(
                        Expression.Equal(prop, falseExpr), param));
            }
        }

        // ── SysUser ──────────────────────────────────────────────
        modelBuilder.Entity<SysUser>(e =>
        {
            e.ToTable("sys_user");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Username).HasColumnName("username").HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.Username).IsUnique().HasDatabaseName("uk_username");
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(256).IsRequired();
            e.Property(x => x.RealName).HasColumnName("real_name").HasMaxLength(64);
            e.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(20);
            e.Property(x => x.WechatOpenid).HasColumnName("wechat_openid").HasMaxLength(128);
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(128);
            e.Property(x => x.Department).HasColumnName("department").HasMaxLength(128);
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue((sbyte)1);
            e.Property(x => x.LastLoginAt).HasColumnName("last_login_at");
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue((sbyte)0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        // ── SysRole ──────────────────────────────────────────────
        modelBuilder.Entity<SysRole>(e =>
        {
            e.ToTable("sys_role");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.RoleCode).HasColumnName("role_code").HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.RoleCode).IsUnique().HasDatabaseName("uk_role_code");
            e.Property(x => x.RoleName).HasColumnName("role_name").HasMaxLength(128).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(255);
            e.Property(x => x.AlarmLevel).HasColumnName("alarm_level").HasDefaultValue((sbyte)0);
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue((sbyte)0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        // ── SysUserRole ──────────────────────────────────────────
        modelBuilder.Entity<SysUserRole>(e =>
        {
            e.ToTable("sys_user_role");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.RoleId).HasColumnName("role_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.User).WithMany(u => u.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Role).WithMany(r => r.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── EnvDataType ──────────────────────────────────────────
        modelBuilder.Entity<EnvDataType>(e =>
        {
            e.ToTable("env_data_type");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.TypeCode).HasColumnName("type_code").HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.TypeCode).IsUnique().HasDatabaseName("uk_type_code");
            e.Property(x => x.TypeName).HasColumnName("type_name").HasMaxLength(128).IsRequired();
            e.Property(x => x.Unit).HasColumnName("unit").HasMaxLength(32);
            e.Property(x => x.DecimalPlaces).HasColumnName("decimal_places").HasDefaultValue((sbyte)2);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(255);
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue((sbyte)0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });

        // ── EnvArea ──────────────────────────────────────────────
        modelBuilder.Entity<EnvArea>(e =>
        {
            e.ToTable("env_area");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.AreaCode).HasColumnName("area_code").HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.AreaCode).IsUnique().HasDatabaseName("uk_area_code");
            e.Property(x => x.AreaName).HasColumnName("area_name").HasMaxLength(128).IsRequired();
            e.Property(x => x.ParentId).HasColumnName("parent_id");
            e.Property(x => x.Level).HasColumnName("level").HasDefaultValue((sbyte)1);
            e.Property(x => x.Path).HasColumnName("path").HasMaxLength(512);
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(255);
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue((sbyte)0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Parent).WithMany(p => p.Children).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.SetNull);
        });

        // ── EnvDevice ────────────────────────────────────────────
        modelBuilder.Entity<EnvDevice>(e =>
        {
            e.ToTable("env_device");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DeviceCode).HasColumnName("device_code").HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.DeviceCode).IsUnique().HasDatabaseName("uk_device_code");
            e.Property(x => x.DeviceSecret).HasColumnName("device_secret").HasMaxLength(256).IsRequired();
            e.Property(x => x.DeviceName).HasColumnName("device_name").HasMaxLength(128).IsRequired();
            e.Property(x => x.AreaId).HasColumnName("area_id");
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(255);
            e.Property(x => x.UploadInterval).HasColumnName("upload_interval").HasDefaultValue(60);
            e.Property(x => x.LastHeartbeatAt).HasColumnName("last_heartbeat_at");
            e.Property(x => x.OnlineStatus).HasColumnName("online_status").HasDefaultValue((sbyte)0);
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue((sbyte)1);
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue((sbyte)0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Area).WithMany(a => a.Devices).HasForeignKey(x => x.AreaId);
        });

        // ── EnvSensor ────────────────────────────────────────────
        modelBuilder.Entity<EnvSensor>(e =>
        {
            e.ToTable("env_sensor");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SensorCode).HasColumnName("sensor_code").HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.SensorCode).IsUnique().HasDatabaseName("uk_sensor_code");
            e.Property(x => x.SensorName).HasColumnName("sensor_name").HasMaxLength(128).IsRequired();
            e.Property(x => x.DeviceId).HasColumnName("device_id");
            e.Property(x => x.DataTypeId).HasColumnName("data_type_id");
            e.Property(x => x.OffsetValue).HasColumnName("offset_value").HasPrecision(10, 4).HasDefaultValue(0m);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(255);
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue((sbyte)1);
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue((sbyte)0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Device).WithMany(d => d.Sensors).HasForeignKey(x => x.DeviceId);
            e.HasOne(x => x.DataType).WithMany(dt => dt.Sensors).HasForeignKey(x => x.DataTypeId);
        });

        // ── EnvCollectData ────────────────────────────────────────
        modelBuilder.Entity<EnvCollectData>(e =>
        {
            e.ToTable("env_collect_data");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DeviceId).HasColumnName("device_id");
            e.Property(x => x.SensorId).HasColumnName("sensor_id");
            e.Property(x => x.AreaId).HasColumnName("area_id");
            e.Property(x => x.DataTypeId).HasColumnName("data_type_id");
            e.Property(x => x.RawValue).HasColumnName("raw_value").HasPrecision(15, 4);
            e.Property(x => x.CalValue).HasColumnName("cal_value").HasPrecision(15, 4);
            e.Property(x => x.CollectedAt).HasColumnName("collected_at");
            e.Property(x => x.ReceivedAt).HasColumnName("received_at");
            e.Property(x => x.IsAlarm).HasColumnName("is_alarm").HasDefaultValue((sbyte)0);
            e.HasIndex(x => new { x.SensorId, x.CollectedAt }).HasDatabaseName("idx_sensor_time");
            e.HasIndex(x => new { x.AreaId, x.DataTypeId, x.CollectedAt }).HasDatabaseName("idx_area_type_time");
            e.HasIndex(x => new { x.DeviceId, x.CollectedAt }).HasDatabaseName("idx_device_time");
        });

        // ── EnvAlarmRule ─────────────────────────────────────────
        modelBuilder.Entity<EnvAlarmRule>(e =>
        {
            e.ToTable("env_alarm_rule");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.DataTypeId).HasColumnName("data_type_id");
            e.Property(x => x.AreaId).HasColumnName("area_id");
            e.Property(x => x.UpperLimit).HasColumnName("upper_limit").HasPrecision(15, 4);
            e.Property(x => x.LowerLimit).HasColumnName("lower_limit").HasPrecision(15, 4);
            e.Property(x => x.TriggerCount).HasColumnName("trigger_count").HasDefaultValue((sbyte)1);
            e.Property(x => x.EscalateMinutes).HasColumnName("escalate_minutes").HasDefaultValue(30);
            e.Property(x => x.MaxLevel).HasColumnName("max_level").HasDefaultValue((sbyte)3);
            e.Property(x => x.IsEnabled).HasColumnName("is_enabled").HasDefaultValue((sbyte)1);
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue((sbyte)0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.DataTypeId, x.AreaId }).HasDatabaseName("idx_data_type_area");
            e.HasOne(x => x.DataType).WithMany(dt => dt.AlarmRules).HasForeignKey(x => x.DataTypeId);
        });

        // ── EnvAlarm ─────────────────────────────────────────────
        modelBuilder.Entity<EnvAlarm>(e =>
        {
            e.ToTable("env_alarm");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SensorId).HasColumnName("sensor_id");
            e.Property(x => x.DeviceId).HasColumnName("device_id");
            e.Property(x => x.AreaId).HasColumnName("area_id");
            e.Property(x => x.DataTypeId).HasColumnName("data_type_id");
            e.Property(x => x.AlarmValue).HasColumnName("alarm_value").HasPrecision(15, 4);
            e.Property(x => x.AlarmType).HasColumnName("alarm_type");
            e.Property(x => x.UpperLimit).HasColumnName("upper_limit").HasPrecision(15, 4);
            e.Property(x => x.LowerLimit).HasColumnName("lower_limit").HasPrecision(15, 4);
            e.Property(x => x.AlarmLevel).HasColumnName("alarm_level").HasDefaultValue((sbyte)1);
            e.Property(x => x.Status).HasColumnName("status").HasDefaultValue((sbyte)0);
            e.Property(x => x.AlarmAt).HasColumnName("alarm_at");
            e.Property(x => x.LastNotifyAt).HasColumnName("last_notify_at");
            e.Property(x => x.NextEscalateAt).HasColumnName("next_escalate_at");
            e.Property(x => x.HandlerUserId).HasColumnName("handler_user_id");
            e.Property(x => x.HandledAt).HasColumnName("handled_at");
            e.Property(x => x.HandleRemark).HasColumnName("handle_remark").HasMaxLength(512);
            e.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue((sbyte)0);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.Status, x.NextEscalateAt }).HasDatabaseName("idx_status_escalate");
            e.HasIndex(x => new { x.AreaId, x.DataTypeId, x.AlarmAt }).HasDatabaseName("idx_area_type_time");
        });

        // ── EnvAlarmNotify ────────────────────────────────────────
        modelBuilder.Entity<EnvAlarmNotify>(e =>
        {
            e.ToTable("env_alarm_notify");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AlarmId).HasColumnName("alarm_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.NotifyLevel).HasColumnName("notify_level");
            e.Property(x => x.NotifyType).HasColumnName("notify_type");
            e.Property(x => x.NotifyStatus).HasColumnName("notify_status").HasDefaultValue((sbyte)0);
            e.Property(x => x.NotifyAt).HasColumnName("notify_at");
            e.Property(x => x.FailReason).HasColumnName("fail_reason").HasMaxLength(255);
            e.HasOne(x => x.Alarm).WithMany().HasForeignKey(x => x.AlarmId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasIndex(x => x.AlarmId).HasDatabaseName("idx_alarm_id");
            e.HasIndex(x => x.UserId).HasDatabaseName("idx_user_id");
        });
    }
}

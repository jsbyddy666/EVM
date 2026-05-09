namespace EvmMonitor.Application.DTOs;

// ── 用户管理 ─────────────────────────────────────────────────────────
public record UserDto(
    long Id, string Username, string? RealName,
    string? Phone, string? Email, string? Department,
    sbyte Status, DateTime? LastLoginAt, DateTime CreatedAt,
    List<RoleSimpleDto> Roles);

public record RoleSimpleDto(long Id, string RoleCode, string RoleName, sbyte AlarmLevel);

public record CreateUserRequest(
    string Username,
    string Password,
    string? RealName,
    string? Phone,
    string? Email,
    string? Department,
    sbyte Status,
    List<long> RoleIds);

public record UpdateUserRequest(
    string? RealName,
    string? Phone,
    string? Email,
    string? Department,
    sbyte Status,
    string? Password,
    List<long> RoleIds);

// ── 角色管理 ─────────────────────────────────────────────────────────
public record RoleDto(
    long Id, string RoleCode, string RoleName, string? Description,
    sbyte AlarmLevel, sbyte IsDeleted, DateTime CreatedAt, DateTime UpdatedAt);

public record CreateRoleRequest(
    string RoleCode,
    string RoleName,
    string? Description,
    sbyte AlarmLevel);

public record UpdateRoleRequest(
    string RoleName,
    string? Description,
    sbyte AlarmLevel);

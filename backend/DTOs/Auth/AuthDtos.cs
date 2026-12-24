using Backend.Models;

namespace Backend.DTOs.Auth;

/// <summary>Label บอกฝ่ายหรือทีม เช่น "ก้อง (ฝ่าย IT)" ใช้แสดงในหน้า login และช่องสลับผู้ใช้</summary>
public sealed record MockUser(Guid Id, string Name, string Label, string Position);
public sealed record MockUserGroup(UserRole Role, string Label, IReadOnlyList<MockUser> Users);
public sealed record MockLoginRequest(Guid UserId);

public sealed record MeResponse(
    Guid Id,
    string Name,
    UserRole Role,
    string? DepartmentCode,
    Guid? NewHireId,
    DateOnly Today,
    bool DemoEnabled,
    string Label,
    string? DepartmentName);

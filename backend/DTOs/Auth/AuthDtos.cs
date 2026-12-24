using Backend.Models;

namespace Backend.DTOs.Auth;

public sealed record MockUser(Guid Id, string Name, string Position);
public sealed record MockUserGroup(UserRole Role, string Label, IReadOnlyList<MockUser> Users);
public sealed record MockLoginRequest(Guid UserId);

public sealed record MeResponse(
    Guid Id,
    string Name,
    UserRole Role,
    string? DepartmentCode,
    Guid? NewHireId,
    DateOnly Today,
    bool DemoEnabled);

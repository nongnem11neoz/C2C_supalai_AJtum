using Backend.Rules;

namespace Backend.DTOs.Checklist;

public sealed record WaitingFor(string Code, string Name, bool IsDocument);

/// <summary>งานเตรียมของ 1 งาน CanEdit บอกว่าผู้ใช้คนนี้กดเปลี่ยนสถานะได้ไหม</summary>
public sealed record TaskView(
    Guid Id, string Code, string Name, string? DepartmentCode, string DepartmentName, bool IsAuto,
    ItemStatus Status, DateOnly StartBy, bool IsLate, DateOnly? StartedOn, DateOnly? DoneOn,
    IReadOnlyList<WaitingFor> Waiting, string? WorkaroundName, DateOnly? WorkaroundRequestedOn, DateOnly? WorkaroundDoneOn,
    bool CanEdit);

public sealed record TaskGroup(string? DepartmentCode, string DepartmentName, IReadOnlyList<TaskView> Tasks);

/// <summary>ฝ่ายเห็นแค่ชื่อ ตำแหน่ง และวันเริ่มงานของพนักงานใหม่ ไม่เห็นอีเมลและเบอร์โทร</summary>
public sealed record DepartmentNewHire(Guid Id, string Name, string Position, DateOnly StartDate);
public sealed record DepartmentTask(DepartmentNewHire NewHire, TaskView Task);

public sealed record StatusRequest(ItemStatus Status);

public sealed record DocumentView(string Code, string Name, DateOnly? SubmittedOn, DateOnly? RemindedOn, bool InUse);
public sealed record DocumentRequest(bool Submitted);

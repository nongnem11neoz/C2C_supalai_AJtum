using Backend.DTOs.Checklist;
using Backend.Models;
using Backend.Rules;

namespace Backend.Services.Checklist;

/// <summary>แปลงงานในฐานข้อมูลเป็นข้อมูลที่หน้าเว็บใช้ พร้อมคิดว่ายังรออะไรอยู่</summary>
public static class TaskViews
{
    /// <summary>สิ่งที่งานนี้ยังต้องรอ พร้อมชื่อที่คนอ่านเข้าใจ ต้องส่งงานทุกงานและเอกสารของพนักงานใหม่คนเดียวกันมา</summary>
    public static List<WaitingFor> Waiting(ChecklistItem item, IReadOnlyCollection<ChecklistItem> all, IEnumerable<NewHireDocument> documents)
    {
        var states = all.ToDictionary(i => i.TemplateCode, i => new TaskState(i.TemplateCode, i.Status == ItemStatus.Done, i.WorkaroundDoneOn is not null));
        var submitted = documents.Where(d => d.SubmittedOn is not null).Select(d => d.Code).ToHashSet();
        var names = all.ToDictionary(i => i.TemplateCode, i => i.Name);
        return TaskWaiting.WaitingFor(item.DependsOn, item.RequiresDocument, states, submitted)
            .Select(w => new WaitingFor(w.Code, w.IsDocument ? DocumentCatalog.NameOf(w.Code) : names[w.Code], w.IsDocument))
            .ToList();
    }

    public static TaskView ToView(ChecklistItem item, IReadOnlyCollection<ChecklistItem> all, IEnumerable<NewHireDocument> documents,
        DateOnly today, bool canEdit) => new(
        item.Id, item.TemplateCode, item.Name, item.DepartmentCode, Departments.NameOf(item.DepartmentCode),
        item.OwnerType == OwnerType.Manager, item.Status, item.StartBy, OnboardingTimeline.IsLate(item.StartBy, item.Status, today),
        item.StartedOn, item.DoneOn, Waiting(item, all, documents),
        item.WorkaroundName, item.WorkaroundRequestedOn, item.WorkaroundDoneOn, canEdit);
}

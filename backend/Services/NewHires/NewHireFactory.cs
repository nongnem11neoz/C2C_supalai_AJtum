using Backend.Models;
using Backend.Rules;

namespace Backend.Services.NewHires;

/// <summary>
/// สร้างของทั้งหมดของพนักงานใหม่ 1 คนจากแม่แบบ: งาน 10, เอกสาร 8, ตาราง 21, รอบฟีดแบ็ก และนัดสำคัญ 3
/// ใช้ตัวเดียวกันทั้งตอน HR กดรับ และตอนใส่ข้อมูลตัวอย่าง ผลจึงตรงกันเสมอ
/// </summary>
public sealed class NewHireFactory(WorkdayCalendar cal, ProbationPlanner planner)
{
    // นัดสำคัญคิดจากวันที่เท่าไรของการทำงาน final คือก่อนครบ 119 วัน 7 วัน
    private static readonly (MilestoneKind Kind, int DayNo)[] MilestoneDays =
        [(MilestoneKind.Day60, 60), (MilestoneKind.Day90, 90), (MilestoneKind.Final, 112)];

    public void Build(NewHire newHire, IEnumerable<ChecklistTemplate> checklist, IEnumerable<ScheduleTemplate> schedule)
    {
        var start = newHire.StartDate;

        // คัดลอกค่าจากแม่แบบมาเก็บ แก้แม่แบบทีหลังจะได้ไม่กระทบคนที่รับไปแล้ว
        newHire.ChecklistItems.AddRange(checklist.Where(t => t.Track == newHire.Track).Select(t => new ChecklistItem
        {
            Id = Guid.CreateVersion7(),
            NewHireId = newHire.Id,
            TemplateCode = t.Code,
            Name = t.Name,
            OwnerType = t.OwnerType,
            DepartmentCode = t.DepartmentCode,
            LeadWorkdays = t.LeadWorkdays,
            TypicalDays = t.TypicalDays,
            DependsOn = [.. t.DependsOn],
            RequiresDocument = t.RequiresDocument,
            WorkaroundName = t.WorkaroundName,
            WorkaroundDays = t.WorkaroundDays,
            CompletedBy = t.CompletedBy,
            SortOrder = t.SortOrder,
            StartBy = cal.WorkdaysBefore(start, t.LeadWorkdays),
        }));

        newHire.Documents.AddRange(DocumentCatalog.All.Select(d => new NewHireDocument { NewHireId = newHire.Id, Code = d.Code }));

        newHire.ScheduleItems.AddRange(schedule.Where(s => s.Track == newHire.Track).Select(s => new ScheduleItem
        {
            Id = Guid.CreateVersion7(),
            NewHireId = newHire.Id,
            WorkdayNo = s.WorkdayNo,
            Date = cal.NthWorkday(start, s.WorkdayNo),
            StartTime = s.StartTime,
            Minutes = s.Minutes,
            Title = s.Title,
            Place = s.Place,
            Needs = [.. s.Needs],
        }));

        newHire.Periods.AddRange(planner.Periods(start).Select(p => new CheckInPeriod
        {
            Id = Guid.CreateVersion7(),
            NewHireId = newHire.Id,
            No = p.No,
            StartsOn = p.StartsOn,
            DueOn = p.DueOn,
            Cadence = p.Cadence,
        }));

        newHire.Milestones.AddRange(MilestoneDays.Select(m => new Milestone
        {
            Id = Guid.CreateVersion7(),
            NewHireId = newHire.Id,
            Kind = m.Kind,
            DueOn = planner.MilestoneDate(start, m.DayNo),
        }));
    }

    /// <summary>
    /// คิดวันที่ทุกอย่างใหม่หลังเลื่อนวันเริ่มงาน เนื้อหาที่กรอกไว้แล้ว (เป้าหมาย อัปเดต ฟีดแบ็ก) ผูกกับรอบตามเลขรอบ จึงไม่หาย
    /// ต้องโหลด ChecklistItems, ScheduleItems, Periods (พร้อม Goals, Update, Feedback) และ Milestones มาก่อน
    /// คืนรอบที่เพิ่มขึ้นใหม่ ผู้เรียกต้อง Add เข้า DbContext เอง เพราะ EF จะเข้าใจว่าแถวที่มี Id แล้วเป็นแถวเดิม
    /// </summary>
    public List<CheckInPeriod> Reschedule(NewHire newHire, DateOnly newStart)
    {
        var added = new List<CheckInPeriod>();
        newHire.StartDate = newStart;
        foreach (var item in newHire.ChecklistItems) item.StartBy = cal.WorkdaysBefore(newStart, item.LeadWorkdays);
        foreach (var slot in newHire.ScheduleItems) slot.Date = cal.NthWorkday(newStart, slot.WorkdayNo);
        foreach (var m in newHire.Milestones) m.DueOn = planner.MilestoneDate(newStart, MilestoneDays.First(x => x.Kind == m.Kind).DayNo);

        var plans = planner.Periods(newStart);
        foreach (var plan in plans)
        {
            var period = newHire.Periods.FirstOrDefault(p => p.No == plan.No);
            if (period is null)
            {
                period = new CheckInPeriod { Id = Guid.CreateVersion7(), NewHireId = newHire.Id, No = plan.No };
                added.Add(period);
            }
            (period.StartsOn, period.DueOn, period.Cadence) = (plan.StartsOn, plan.DueOn, plan.Cadence);
        }

        // ไม่มีวันหยุดบริษัทจะได้ 11 รอบเสมอ รอบที่เกินมีได้เมื่อมีวันหยุด ลบได้เฉพาะรอบที่ยังไม่มีเนื้อหา
        // รอบเกินที่มีเนื้อหาแล้วเก็บไว้ต่อท้ายรอบสุดท้าย เนื้อหาจะได้ไม่หาย
        var last = plans[^1];
        foreach (var extra in newHire.Periods.Where(p => p.No > last.No).ToList())
        {
            if (extra.Goals.Count == 0 && extra.Update is null && extra.Feedback is null) newHire.Periods.Remove(extra);
            else (extra.StartsOn, extra.DueOn) = (last.DueOn, last.DueOn);
        }
        return added;
    }
}

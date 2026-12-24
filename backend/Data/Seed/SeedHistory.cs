using Backend.Models;
using Backend.Rules;
using static Backend.Data.Seed.SeedIds;

namespace Backend.Data.Seed;

/// <summary>
/// สถานะตั้งต้นของปาล์มและนัท (SPEC ข้อ 12.2 และ 12.7) เติมหลัง NewHireFactory สร้างของจากแม่แบบแล้ว
/// วันที่ที่ SPEC ไม่ได้บอก (เช่น วันที่ส่งเอกสาร) ตั้งขึ้นเองให้อยู่ก่อนวันนี้ของระบบ
/// </summary>
public static class SeedHistory
{
    private static readonly Dictionary<string, Guid> DepartmentStaff = new()
    {
        [Departments.It] = Kong, [Departments.Admin] = Nok, [Departments.Finance] = Fon, [Departments.Hr] = Prae,
    };

    /// <summary>ปาล์ม: ส่งเอกสารแล้ว 5 ขาด photo, bankbook, medical งาน orientation กับ parking เสร็จ 12 ม.ค.</summary>
    public static void Palm(NewHire palm)
    {
        string[] missing = ["photo", "bankbook", "medical"];
        foreach (var doc in palm.Documents.Where(d => !missing.Contains(d.Code))) doc.SubmittedOn = new(2027, 1, 11);
        foreach (var item in palm.ChecklistItems.Where(i => i.TemplateCode is "orientation" or "parking"))
            MarkDone(item, new(2027, 1, 12));
    }

    /// <summary>นัท: เตรียมของครบ ตารางเดือนแรกติ๊กครบ ฟีดแบ็กรอบ 1–7 อ่านแล้ว รอบ 8 ยังไม่มีฟีดแบ็ก นัดวันที่ 60 คุยแล้ว</summary>
    public static void Nat(NewHire nat)
    {
        foreach (var doc in nat.Documents) doc.SubmittedOn = new(2026, 10, 7);
        foreach (var item in nat.ChecklistItems) MarkDone(item, new(2026, 10, 14));
        foreach (var slot in nat.ScheduleItems) slot.DoneOn = slot.Date;

        foreach (var (no, goal, doneWhen, finished, stuck, feedback) in NatRounds)
        {
            var period = nat.Periods.Single(p => p.No == no);
            var finishedGoal = feedback is not null;
            period.Goals.Add(new Goal
            {
                Id = Guid.CreateVersion7(), PeriodId = period.Id, Title = goal, DoneWhen = doneWhen,
                // เป้าหมายรอบ 1 เป็นงานชิ้นแรก งานของหัวหน้า first_task จึงเสร็จตามข้อมูลจริง
                IsFirstTask = no == 1,
                CreatedOn = no == 1 ? new(2026, 10, 14) : period.StartsOn,
                DoneOn = finishedGoal ? period.DueOn : null,
            });
            if (finished is not null)
                period.Update = new ProgressUpdate
                {
                    Id = Guid.CreateVersion7(), PeriodId = period.Id, Finished = finished, StuckWith = stuck, UpdatedOn = period.DueOn,
                };
            if (feedback is { } f)
                period.Feedback = new Feedback
                {
                    Id = Guid.CreateVersion7(), PeriodId = period.Id, Verdict = f.Verdict, Message = f.Message, NextStep = f.NextStep,
                    GivenById = Ake, GivenOn = period.DueOn, ReadOn = period.DueOn,
                };
        }

        var day60 = nat.Milestones.Single(m => m.Kind == MilestoneKind.Day60);
        day60.HeldOn = new(2026, 12, 14);
        day60.Summary = "ทำงานทดสอบได้เอง เหลือเรื่องเครื่องมือทดสอบอัตโนมัติ";
    }

    private static void MarkDone(ChecklistItem item, DateOnly on)
    {
        item.Status = ItemStatus.Done;
        item.StartedOn = on;
        item.DoneOn = on;
        // งานของหัวหน้าระบบเปลี่ยนสถานะให้เอง จึงไม่มีคนกด
        item.DoneById = item.DepartmentCode is null ? null : DepartmentStaff[item.DepartmentCode];
    }

    private sealed record SeedFeedback(Verdict Verdict, string Message, string? NextStep = null);

    // รอบ, เป้าหมาย, รู้ได้ยังไงว่าเสร็จ (เขียนขึ้นเอง), นัทเขียนว่าเสร็จ, ติดเรื่อง, ฟีดแบ็กของเอก
    private static readonly (int, string, string, string?, string?, SeedFeedback?)[] NatRounds =
    [
        (1, "เขียนกรณีทดสอบหน้า login 10 กรณี", "มีกรณีทดสอบครบ 10 กรณี และ Buddy อ่านแล้ว",
            "เขียนครบ 10 กรณีแล้ว", "ยังไม่คุ้นกับเครื่องมือจดบั๊ก", new(Verdict.OnTrack, "กรณีทดสอบครอบคลุมดี")),
        (2, "จดบั๊กที่เจอให้ครบขั้นตอน", "คนแก้อ่านแล้วทำตามขั้นตอนจนเจอบั๊กได้เอง",
            "จดไปแล้ว 6 เรื่อง", "ไม่แน่ใจว่าต้องแนบภาพทุกครั้งไหม",
            new(Verdict.Adjust, "รายละเอียดยังไม่พอให้คนแก้ทำตามได้", "ใช้แบบฟอร์มของทีม และให้ Buddy ดู 2 เรื่องแรก")),
        (3, "จดบั๊กตามแบบฟอร์มของทีม", "บั๊กที่จดใช้แบบฟอร์มของทีมครบทุกช่อง",
            "ใช้แบบฟอร์มแล้ว 8 เรื่อง", null, new(Verdict.OnTrack, "อ่านแล้วแก้ตามได้เลย")),
        (4, "ทดสอบหน้าชำระเงินด้วยตัวเอง", "ทดสอบครบทุกช่องทางชำระเงิน และส่งผลให้ทีม",
            "ทดสอบครบ 3 ช่องทาง", null, new(Verdict.OnTrack, "เจอเรื่องสำคัญก่อนขึ้นระบบจริง")),
        (5, "เริ่มใช้เครื่องมือทดสอบอัตโนมัติ", "รันชุดทดสอบตัวอย่างในเครื่องตัวเองได้",
            "รันตัวอย่างได้แล้ว", "ตั้งค่าเครื่องมือยังไม่ผ่าน",
            new(Verdict.Adjust, "ลองเองนานเกินไปก่อนถาม", "ติดเกิน 30 นาทีให้ถาม Buddy ได้เลย")),
        (6, "เขียนทดสอบอัตโนมัติ 3 กรณี", "ทดสอบ 3 กรณีรันผ่านในเครื่องของทีม",
            "ครบ 3 กรณีแล้ว", null, new(Verdict.OnTrack, "รันกี่ครั้งก็ได้ผลเหมือนเดิม")),
        (7, "ดูแลการทดสอบของงานเดือนธันวาคม", "งานเดือนธันวาคมทดสอบครบก่อนวันส่ง",
            "ปิดครบตามกำหนด", null, new(Verdict.OnTrack, "วางแผนงานเองได้แล้ว")),
        (8, "เขียนสรุปผลทดสอบส่งทีม", "ทีมได้รับสรุปผลทดสอบ และหัวหน้าอ่านแล้ว",
            "ส่งแล้ว 1 ฉบับ", "ไม่แน่ใจว่าต้องเขียนละเอียดแค่ไหน", null),
        (9, "สอนเพื่อนในทีมใช้ชุดทดสอบอัตโนมัติ", "เพื่อนในทีมรันชุดทดสอบได้เอง 1 คน",
            null, null, null),
    ];
}

using Backend.Models;
using Backend.Rules;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ManpowerInboxItem> ManpowerInboxItems => Set<ManpowerInboxItem>();
    public DbSet<NewHire> NewHires => Set<NewHire>();
    public DbSet<NewHireDocument> NewHireDocuments => Set<NewHireDocument>();
    public DbSet<ChecklistTemplate> ChecklistTemplates => Set<ChecklistTemplate>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<ScheduleTemplate> ScheduleTemplates => Set<ScheduleTemplate>();
    public DbSet<ScheduleItem> ScheduleItems => Set<ScheduleItem>();
    public DbSet<CheckInPeriod> CheckInPeriods => Set<CheckInPeriod>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<GoalSuggestion> GoalSuggestions => Set<GoalSuggestion>();
    public DbSet<ProgressUpdate> ProgressUpdates => Set<ProgressUpdate>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<Milestone> Milestones => Set<Milestone>();
    public DbSet<HelpTopic> HelpTopics => Set<HelpTopic>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<MissionSubmission> MissionSubmissions => Set<MissionSubmission>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Prize> Prizes => Set<Prize>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // เก็บ enum เป็นข้อความ เปิดดูในฐานข้อมูลแล้วอ่านออกเลย
        builder.Properties<UserRole>().HaveConversion<string>();
        builder.Properties<OwnerType>().HaveConversion<string>();
        builder.Properties<CompletedBy>().HaveConversion<string>();
        builder.Properties<ItemStatus>().HaveConversion<string>();
        builder.Properties<Cadence>().HaveConversion<string>();
        builder.Properties<Verdict>().HaveConversion<string>();
        builder.Properties<MilestoneKind>().HaveConversion<string>();
        builder.Properties<ContactType>().HaveConversion<string>();
        builder.Properties<AlertType>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ManpowerInboxItem>().HasIndex(x => x.ExternalId).IsUnique();
        b.Entity<ManpowerInboxItem>().HasOne<User>().WithMany().HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<NewHire>(e =>
        {
            e.HasIndex(x => x.ManpowerExternalId).IsUnique();
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.BuddyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.AcceptedById).OnDelete(DeleteBehavior.Restrict);
            e.Ignore(x => x.DisplayName);
        });

        b.Entity<NewHireDocument>().HasKey(x => new { x.NewHireId, x.Code });
        b.Entity<NewHire>().HasMany(x => x.Documents).WithOne().HasForeignKey(x => x.NewHireId);

        b.Entity<ChecklistTemplate>().HasKey(x => new { x.Code, x.Track });

        b.Entity<ChecklistItem>().HasIndex(x => new { x.NewHireId, x.TemplateCode }).IsUnique();
        b.Entity<NewHire>().HasMany(x => x.ChecklistItems).WithOne().HasForeignKey(x => x.NewHireId);

        b.Entity<ScheduleItem>().HasIndex(x => new { x.NewHireId, x.WorkdayNo, x.StartTime }).IsUnique();
        b.Entity<NewHire>().HasMany(x => x.ScheduleItems).WithOne().HasForeignKey(x => x.NewHireId);

        b.Entity<CheckInPeriod>().HasIndex(x => new { x.NewHireId, x.No }).IsUnique();
        b.Entity<NewHire>().HasMany(x => x.Periods).WithOne().HasForeignKey(x => x.NewHireId);
        b.Entity<CheckInPeriod>().HasMany(x => x.Goals).WithOne().HasForeignKey(x => x.PeriodId);

        // รอบละ 1 อัปเดตและ 1 ฟีดแบ็ก unique index กันกดพร้อมกันแล้วได้ 2 แถว
        b.Entity<CheckInPeriod>().HasOne(x => x.Update).WithOne().HasForeignKey<ProgressUpdate>(x => x.PeriodId);
        b.Entity<CheckInPeriod>().HasOne(x => x.Feedback).WithOne().HasForeignKey<Feedback>(x => x.PeriodId);
        b.Entity<Feedback>().HasOne<User>().WithMany().HasForeignKey(x => x.GivenById).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Milestone>().HasIndex(x => new { x.NewHireId, x.Kind }).IsUnique();
        b.Entity<NewHire>().HasMany(x => x.Milestones).WithOne().HasForeignKey(x => x.NewHireId);

        b.Entity<HelpTopic>().HasOne<User>().WithMany().HasForeignKey(x => x.ContactUserId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Alert>(e =>
        {
            e.HasOne<NewHire>().WithMany().HasForeignKey(x => x.NewHireId);
            e.HasOne<HelpTopic>().WithMany().HasForeignKey(x => x.HelpTopicId).OnDelete(DeleteBehavior.Restrict);
            // แจ้งเตือนที่ยังเปิดอยู่ของเรื่องเดียวกันมีได้อันเดียว ส่วน no_one_to_ask กดได้หลายครั้ง
            // enum เก็บเป็นชื่อแบบ C# เงื่อนไขจึงต้องเขียน FeedbackOverdue ไม่ใช่ feedback_overdue
            e.HasIndex(x => new { x.Type, x.NewHireId }).IsUnique()
                .HasFilter("\"ResolvedOn\" IS NULL AND \"Type\" IN ('FeedbackOverdue', 'NoBuddy')");
        });

        b.Entity<MissionSubmission>(e =>
        {
            e.Property(x => x.Payload).HasColumnType("jsonb");
            e.HasIndex(x => new { x.NewHireId, x.MissionCode }).IsUnique();
            e.HasOne<NewHire>().WithMany().HasForeignKey(x => x.NewHireId);
        });

        b.Entity<Ticket>().HasIndex(x => new { x.NewHireId, x.MissionCode }).IsUnique();
        b.Entity<Ticket>().HasOne<NewHire>().WithMany().HasForeignKey(x => x.NewHireId);

        b.Entity<Prize>().ToTable(t => t.HasCheckConstraint("CK_Prizes_Stock_NotNegative", "\"Stock\" >= 0"));

        b.Entity<Coupon>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.HasOne<NewHire>().WithMany().HasForeignKey(x => x.NewHireId);
            e.HasOne<Prize>().WithMany().HasForeignKey(x => x.PrizeId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AppSetting>().HasKey(x => x.Key);
    }
}

using System;
using Hafiz.Domain.Common;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Class> Classes { get; set; }
    public DbSet<Parent> Parents { get; set; }
    public DbSet<Student> Students { get; set; }
    public DbSet<Teacher> Teachers { get; set; }
    public DbSet<WirdAssignment> WirdAssignments { get; set; }
    public DbSet<StudentAttendance> StudentAttendances { get; set; }
    public DbSet<TeacherAttendance> teacherAttendances { get; set; }
    public DbSet<Video> Videos { get; set; }
    public DbSet<ParentNote> ParentNotes { get; set; }
    public DbSet<Institute> Institutes { get; set; }
    public DbSet<StudentRoutinePlan> StudentRoutinePlans { get; set; }
    public DbSet<StudyProgram> StudyPrograms { get; set; }
    public DbSet<Matn> Matns { get; set; }
    public DbSet<MatnAssignment> MatnAssignments { get; set; }
    public DbSet<StudentMatnProgress> StudentMatnProgresses { get; set; }
    public DbSet<CertificateTemplate> CertificateTemplates { get; set; }
    public DbSet<CertificateTemplateVersion> CertificateTemplateVersions { get; set; }
    public DbSet<Certificate> Certificates { get; set; }
    public DbSet<CertificateAuditLog> CertificateAuditLogs { get; set; }
    public DbSet<InstituteSettings> InstituteSettings { get; set; }
    public DbSet<ContactMessage> ContactMessages { get; set; }

    // Sanad & Ijaza System
    public DbSet<QuranRiwaya> QuranRiwayas { get; set; }
    public DbSet<SanadChain> SanadChains { get; set; }
    public DbSet<SanadChainLink> SanadChainLinks { get; set; }
    public DbSet<StudentSanadTrack> StudentSanadTracks { get; set; }
    public DbSet<SanadSession> SanadSessions { get; set; }
    public DbSet<SanadEvaluation> SanadEvaluations { get; set; }
    public DbSet<StudentSanad> StudentSanads { get; set; }

    // Points, Rewards & Leaderboard System
    public DbSet<InstitutePointsSettings> InstitutePointsSettings { get; set; }
    public DbSet<PointsRule> PointsRules { get; set; }
    public DbSet<PointsSeason> PointsSeasons { get; set; }
    public DbSet<StudentPointsTransaction> StudentPointsTransactions { get; set; }
    public DbSet<StudentPointsBalance> StudentPointsBalances { get; set; }
    public DbSet<StudentSeasonPoints> StudentSeasonPoints { get; set; }
    public DbSet<Reward> Rewards { get; set; }
    public DbSet<RewardRedemption> RewardRedemptions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // to not ignore the base modelBuilder configurations

        // Global Query Filters لإخفاء المحذوفين ناعماً
        modelBuilder.Entity<User>().HasQueryFilter(u => !u.IsDeleted);
        modelBuilder.Entity<Student>().HasQueryFilter(s => !s.IsDeleted);
        modelBuilder.Entity<Teacher>().HasQueryFilter(t => !t.IsDeleted);
        modelBuilder.Entity<Class>().HasQueryFilter(c => !c.IsDeleted);
        modelBuilder.Entity<Institute>().HasQueryFilter(i => !i.IsDeleted);
        modelBuilder.Entity<Parent>().HasQueryFilter(p => !p.IsDeleted);
        modelBuilder.Entity<StudyProgram>().HasQueryFilter(sp => !sp.IsDeleted);
        modelBuilder.Entity<Matn>().HasQueryFilter(m => !m.IsDeleted);
        modelBuilder.Entity<StudentMatnProgress>().HasQueryFilter(smp => !smp.IsDeleted);
        modelBuilder.Entity<CertificateTemplate>().HasQueryFilter(ct => !ct.IsDeleted);
        modelBuilder.Entity<Certificate>().HasQueryFilter(c => !c.IsDeleted);

        // Sanad & Ijaza System Filters
        modelBuilder.Entity<QuranRiwaya>().HasQueryFilter(r => !r.IsDeleted);
        modelBuilder.Entity<SanadChain>().HasQueryFilter(sc => !sc.IsDeleted);
        modelBuilder.Entity<StudentSanadTrack>().HasQueryFilter(sst => !sst.IsDeleted);
        modelBuilder.Entity<SanadSession>().HasQueryFilter(ss => !ss.IsDeleted);
        modelBuilder.Entity<SanadEvaluation>().HasQueryFilter(se => !se.IsDeleted);
        modelBuilder.Entity<StudentSanad>().HasQueryFilter(ssan => !ssan.IsDeleted);

        modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique(); // Ensure unique usernames even if soft-deleted because i might return the user
        modelBuilder
            .Entity<Class>()
            .HasMany(c => c.Teachers)
            .WithMany(t => t.Classes)
            .UsingEntity<Dictionary<string, object>>( // automatically creates join table
                "ClassTeachers", // join table name
                j =>
                    j.HasOne<Teacher>()
                        .WithMany()
                        .HasForeignKey("TeacherId")
                        .OnDelete(DeleteBehavior.Cascade),
                j =>
                    j.HasOne<Class>()
                        .WithMany()
                        .HasForeignKey("ClassId")
                        .OnDelete(DeleteBehavior.Cascade)
            );

        // Student → User
        modelBuilder
            .Entity<Student>()
            .HasOne(s => s.StudentInfo)
            .WithOne(u => u.Student)
            .HasForeignKey<Student>(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict); // ⛔ Prevent cascade delete

        // Student → Parent
        modelBuilder
            .Entity<Student>()
            .HasOne(s => s.Parent)
            .WithMany(p => p.Students)
            .HasForeignKey(s => s.ParentId)
            .OnDelete(DeleteBehavior.Restrict); // ⛔ Prevent cascade delete

        modelBuilder
            .Entity<Class>()
            .HasMany(c => c.Students)
            .WithMany(t => t.Classes)
            .UsingEntity<Dictionary<string, object>>( // automatically creates join table
                "ClassStudents", // join table name
                j =>
                    j.HasOne<Student>()
                        .WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.Cascade),
                j =>
                    j.HasOne<Class>()
                        .WithMany()
                        .HasForeignKey("ClassId")
                        .OnDelete(DeleteBehavior.Cascade)
            );

        modelBuilder
            .Entity<Teacher>()
            .HasMany(t => t.Attendances)
            .WithOne(a => a.Teacher)
            .HasForeignKey(a => a.TeacherId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<TeacherAttendance>()
            .HasOne(a => a.Class)
            .WithMany(c => c.TeacherAttendance)
            .HasForeignKey(a => a.ClassId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Student>()
            .HasMany(s => s.Attendances)
            .WithOne(a => a.Student)
            .HasForeignKey(a => a.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<StudentAttendance>()
            .HasOne(a => a.Class)
            .WithMany(c => c.StudentAttendances)
            .HasForeignKey(a => a.ClassId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Student>()
            .HasMany(s => s.wirds)
            .WithOne(a => a.Student)
            .HasForeignKey(a => a.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder
            .Entity<WirdAssignment>()
            .HasOne(a => a.Student)
            .WithMany(c => c.wirds)
            .HasForeignKey(w => w.StudentId);

        // Wird belongs to the class it was assigned within. SetNull on delete so
        // deleting a class doesn't wipe historical wirds — they just lose the class link.
        modelBuilder
            .Entity<WirdAssignment>()
            .HasOne(w => w.Class)
            .WithMany()
            .HasForeignKey(w => w.ClassId)
            .OnDelete(DeleteBehavior.SetNull);

        // High-performance composite index for latest-wird and historical queries
        modelBuilder
            .Entity<WirdAssignment>()
            .HasIndex(w => new
            {
                w.StudentId,
                w.Type,
                w.AssignedDate,
            })
            .HasDatabaseName("IX_WirdAssignments_Student_Type_Date");

        //parent --> student
        modelBuilder
            .Entity<Parent>()
            .HasMany(p => p.Students)
            .WithOne(s => s.Parent)
            .HasForeignKey(s => s.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Student>()
            .HasOne(s => s.Parent)
            .WithMany(p => p.Students)
            .HasForeignKey(s => s.ParentId)
            .OnDelete(DeleteBehavior.SetNull);

        // ParentNote relationships
        modelBuilder
            .Entity<ParentNote>()
            .HasOne(pn => pn.Student)
            .WithMany()
            .HasForeignKey(pn => pn.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<ParentNote>()
            .HasOne(pn => pn.CreatedByUser)
            .WithMany()
            .HasForeignKey(pn => pn.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Class>()
            .HasMany(c => c.StudentAttendances)
            .WithOne(sa => sa.Class)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder
            .Entity<Class>()
            .HasMany(c => c.TeacherAttendance)
            .WithOne(sa => sa.Class)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<Institute>()
            .HasMany(i => i.Users)
            .WithOne(u => u.Institute)
            .HasForeignKey(u => u.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder
            .Entity<Institute>()
            .HasMany(i => i.Classes)
            .WithOne(c => c.Institute)
            .HasForeignKey(c => c.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        // StudyProgram configurations
        modelBuilder
            .Entity<StudyProgram>()
            .HasOne(sp => sp.Institute)
            .WithMany()
            .HasForeignKey(sp => sp.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        // One StudyProgram -> Many Matuns
        modelBuilder
            .Entity<StudyProgram>()
            .HasMany(sp => sp.Matuns)
            .WithOne(m => m.StudyProgram)
            .HasForeignKey(m => m.StudyProgramId)
            .OnDelete(DeleteBehavior.Restrict);

        // Class -> StudyProgram
        modelBuilder
            .Entity<Class>()
            .HasOne(c => c.StudyProgram)
            .WithMany(sp => sp.Classes)
            .HasForeignKey(c => c.StudyProgramId)
            .OnDelete(DeleteBehavior.Restrict);

        // MatnAssignment configurations
        modelBuilder
            .Entity<MatnAssignment>()
            .HasOne(ma => ma.Student)
            .WithMany()
            .HasForeignKey(ma => ma.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<MatnAssignment>()
            .HasOne(ma => ma.Class)
            .WithMany()
            .HasForeignKey(ma => ma.ClassId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<MatnAssignment>()
            .HasOne(ma => ma.Matn)
            .WithMany()
            .HasForeignKey(ma => ma.MatnId)
            .OnDelete(DeleteBehavior.SetNull);

        // StudentMatnProgress configurations
        modelBuilder.Entity<StudentMatnProgress>(entity =>
        {
            entity
                .HasOne(smp => smp.Student)
                .WithMany()
                .HasForeignKey(smp => smp.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasOne(smp => smp.Matn)
                .WithMany()
                .HasForeignKey(smp => smp.MatnId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(smp => smp.LastUpdatedByTeacher)
                .WithMany()
                .HasForeignKey(smp => smp.LastUpdatedByTeacherId)
                .OnDelete(DeleteBehavior.SetNull);

            entity
                .HasIndex(smp => new { smp.StudentId, smp.MatnId })
                .IsUnique()
                .HasDatabaseName("IX_StudentMatnProgresses_StudentId_MatnId");
        });

        // Composite Performance & Multi-Tenancy Indexes
        modelBuilder
            .Entity<StudyProgram>()
            .HasIndex(sp => new { sp.InstituteId, sp.Type })
            .HasDatabaseName("IX_StudyPrograms_InstituteId_Type");

        modelBuilder
            .Entity<Matn>()
            .HasIndex(m => m.StudyProgramId)
            .HasDatabaseName("IX_Matns_StudyProgramId");

        modelBuilder
            .Entity<Matn>()
            .HasIndex(m => new { m.StudyProgramId, m.Order })
            .HasDatabaseName("IX_Matns_StudyProgramId_Order");

        modelBuilder
            .Entity<Class>()
            .HasIndex(c => new { c.InstituteId, c.StudyProgramId })
            .HasDatabaseName("IX_Classes_InstituteId_StudyProgramId");

        modelBuilder
            .Entity<MatnAssignment>()
            .HasIndex(ma => new
            {
                ma.StudentId,
                ma.ClassId,
                ma.AssignedDate,
            })
            .HasDatabaseName("IX_MatnAssignments_Student_Class_Date");

        modelBuilder
            .Entity<MatnAssignment>()
            .HasIndex(ma => ma.MatnId)
            .HasDatabaseName("IX_MatnAssignments_MatnId");

        // Certificate Templates
        modelBuilder.Entity<CertificateTemplate>(entity =>
        {
            entity
                .HasOne(ct => ct.Institute)
                .WithMany()
                .HasForeignKey(ct => ct.InstituteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasMany(ct => ct.Versions)
                .WithOne(v => v.Template)
                .HasForeignKey(v => v.TemplateId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasIndex(ct => new
                {
                    ct.InstituteId,
                    ct.Type,
                    ct.IsDefault,
                })
                .IsUnique()
                .HasFilter("[IsDefault] = 1")
                .HasDatabaseName("IX_CertificateTemplates_Institute_Type_Default");
        });

        // Certificate Template Versions
        modelBuilder.Entity<CertificateTemplateVersion>(entity =>
        {
            entity
                .HasIndex(v => new { v.TemplateId, v.VersionNumber })
                .IsUnique()
                .HasDatabaseName("IX_CertificateTemplateVersions_Template_Version");
        });

        // Certificates
        modelBuilder.Entity<Certificate>(entity =>
        {
            entity
                .HasOne(c => c.Institute)
                .WithMany()
                .HasForeignKey(c => c.InstituteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(c => c.Student)
                .WithMany()
                .HasForeignKey(c => c.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(c => c.Template)
                .WithMany(t => t.Certificates)
                .HasForeignKey(c => c.TemplateId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(c => c.TemplateVersion)
                .WithMany()
                .HasForeignKey(c => c.TemplateVersionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasIndex(c => c.VerificationToken)
                .IsUnique()
                .HasDatabaseName("IX_Certificates_VerificationToken");

            entity
                .HasIndex(c => new { c.InstituteId, c.CertificateNumber })
                .IsUnique()
                .HasDatabaseName("IX_Certificates_Institute_CertNumber");

            entity
                .HasIndex(c => new { c.StudentId, c.Type })
                .HasDatabaseName("IX_Certificates_Student_Type");

            entity
                .HasIndex(c => c.SourceEntityId)
                .HasDatabaseName("IX_Certificates_SourceEntityId");
        });

        // Certificate Audit Logs
        modelBuilder.Entity<CertificateAuditLog>(entity =>
        {
            entity
                .HasOne(al => al.Institute)
                .WithMany()
                .HasForeignKey(al => al.InstituteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasIndex(al => new { al.InstituteId, al.EntityId })
                .HasDatabaseName("IX_CertificateAuditLogs_Institute_Entity");

            entity
                .HasIndex(al => al.PerformedAt)
                .HasDatabaseName("IX_CertificateAuditLogs_PerformedAt");
        });

        // ==========================================
        // Sanad & Ijaza System Fluent Configurations
        // ==========================================

        // QuranRiwaya
        modelBuilder.Entity<QuranRiwaya>(entity =>
        {
            entity
                .HasOne(r => r.Institute)
                .WithMany()
                .HasForeignKey(r => r.InstituteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasIndex(r => new
                {
                    r.InstituteId,
                    r.Qiraah,
                    r.Rawi,
                    r.Tariq,
                })
                .HasDatabaseName("IX_QuranRiwayas_RiwayaComposite");
        });

        // SanadChain
        modelBuilder.Entity<SanadChain>(entity =>
        {
            entity
                .HasOne(c => c.Institute)
                .WithMany()
                .HasForeignKey(c => c.InstituteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(c => c.Teacher)
                .WithMany(t => t.SanadChains)
                .HasForeignKey(c => c.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(c => c.Riwaya)
                .WithMany(r => r.SanadChains)
                .HasForeignKey(c => c.RiwayaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(c => c.VerifiedByUser)
                .WithMany()
                .HasForeignKey(c => c.VerifiedBy)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasMany(c => c.Links)
                .WithOne(l => l.SanadChain)
                .HasForeignKey(l => l.SanadChainId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // SanadChainLink
        modelBuilder.Entity<SanadChainLink>(entity =>
        {
            entity
                .HasIndex(l => new { l.SanadChainId, l.Order })
                .IsUnique()
                .HasDatabaseName("IX_SanadChainLinks_Chain_Order");
        });

        // StudentSanadTrack
        modelBuilder.Entity<StudentSanadTrack>(entity =>
        {
            entity
                .HasOne(t => t.Institute)
                .WithMany()
                .HasForeignKey(t => t.InstituteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(t => t.Student)
                .WithMany(s => s.SanadTracks)
                .HasForeignKey(t => t.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(t => t.Class)
                .WithMany()
                .HasForeignKey(t => t.ClassId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(t => t.MujizTeacher)
                .WithMany()
                .HasForeignKey(t => t.MujizTeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(t => t.Riwaya)
                .WithMany(r => r.Tracks)
                .HasForeignKey(t => t.RiwayaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(t => t.IntendedChain)
                .WithMany()
                .HasForeignKey(t => t.IntendedChainId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(t => t.TotalPages).HasPrecision(6, 2);
            entity.Property(t => t.CompletedPages).HasPrecision(6, 2);

            // One open track per (Student, Riwaya, TrackType). Open means Active (1), Paused (2), ReadyForFinalExam (3)
            entity
                .HasIndex(t => new
                {
                    t.StudentId,
                    t.RiwayaId,
                    t.TrackType,
                })
                .HasFilter("[IsDeleted] = 0 AND [Status] IN (1, 2, 3)")
                .IsUnique()
                .HasDatabaseName("IX_StudentSanadTracks_OpenTrack");
        });

        // SanadSession
        modelBuilder.Entity<SanadSession>(entity =>
        {
            entity
                .HasOne(s => s.Track)
                .WithMany(t => t.Sessions)
                .HasForeignKey(s => s.TrackId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasOne(s => s.Student)
                .WithMany()
                .HasForeignKey(s => s.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(s => s.Class)
                .WithMany()
                .HasForeignKey(s => s.ClassId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(s => s.Teacher)
                .WithMany()
                .HasForeignKey(s => s.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(s => s.Amount).HasPrecision(6, 2);
            entity.Property(s => s.EquivalentPages).HasPrecision(5, 2);

            entity
                .HasIndex(s => new { s.TrackId, s.AssignedDate })
                .HasDatabaseName("IX_SanadSessions_Track_Date");

            entity
                .HasIndex(s => new { s.ClassId, s.AssignedDate })
                .HasDatabaseName("IX_SanadSessions_Class_Date");
        });

        // SanadEvaluation
        modelBuilder.Entity<SanadEvaluation>(entity =>
        {
            entity
                .HasOne(e => e.Track)
                .WithMany(t => t.Evaluations)
                .HasForeignKey(e => e.TrackId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasOne(e => e.ExaminerTeacher)
                .WithMany()
                .HasForeignKey(e => e.ExaminerTeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(e => e.Score).HasPrecision(5, 2);
        });

        // StudentSanad
        modelBuilder.Entity<StudentSanad>(entity =>
        {
            entity
                .HasOne(s => s.Institute)
                .WithMany()
                .HasForeignKey(s => s.InstituteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(s => s.Student)
                .WithMany(st => st.Sanads)
                .HasForeignKey(s => s.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(s => s.Track)
                .WithOne(t => t.ResultingSanad)
                .HasForeignKey<StudentSanad>(s => s.TrackId)
                .OnDelete(DeleteBehavior.SetNull);

            entity
                .HasOne(s => s.Riwaya)
                .WithMany(r => r.StudentSanads)
                .HasForeignKey(s => s.RiwayaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(s => s.MujizTeacher)
                .WithMany()
                .HasForeignKey(s => s.MujizTeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(s => s.SanadChain)
                .WithMany()
                .HasForeignKey(s => s.SanadChainId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(s => s.Certificate)
                .WithMany()
                .HasForeignKey(s => s.CertificateId)
                .OnDelete(DeleteBehavior.SetNull);

            entity
                .HasOne(s => s.RevokedByUser)
                .WithMany()
                .HasForeignKey(s => s.RevokedBy)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(s => s.FinalScore).HasPrecision(5, 2);

            entity
                .HasIndex(s => s.TrackId)
                .HasFilter("[TrackId] IS NOT NULL")
                .IsUnique()
                .HasDatabaseName("IX_StudentSanads_TrackId");

            entity
                .HasIndex(s => new { s.StudentId, s.RiwayaId })
                .HasDatabaseName("IX_StudentSanads_Student_Riwaya");
        });

        // StudentRoutinePlan Sanad precision
        modelBuilder.Entity<StudentRoutinePlan>(entity =>
        {
            entity.Property(p => p.SanadAmount).HasPrecision(4, 2);
            entity.Property(p => p.SanadEquivalentPages).HasPrecision(5, 2);
        });

        // Keep query filter aligned with Institute's soft-delete filter
        modelBuilder.Entity<InstituteSettings>().HasQueryFilter(s => !s.Institute.IsDeleted);
        modelBuilder.Entity<InstituteSettings>(entity =>
        {
            entity.HasKey(s => s.InstituteId);

            entity
                .HasOne(s => s.Institute)
                .WithOne(i => i.Settings)
                .HasForeignKey<InstituteSettings>(s => s.InstituteId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.OwnsOne(
                s => s.StudentInactivity,
                owned =>
                {
                    owned.Property(p => p.AutoArchiveEnabled).HasDefaultValue(false);
                    owned.Property(p => p.ThresholdDays).HasDefaultValue(30);
                    owned.Property(p => p.CountExcusedAsActive).HasDefaultValue(true);
                    owned.Property(p => p.RequireRecordedAbsence).HasDefaultValue(false);
                }
            );

            entity.OwnsOne(
                s => s.Attendance,
                owned =>
                {
                    owned.Property(p => p.AutoMarkPresentOnWird).HasDefaultValue(true);
                }
            );
        });
        // Composite index to make daily inactivity scans fast
        modelBuilder
            .Entity<StudentAttendance>()
            .HasIndex(a => new
            {
                a.StudentId,
                a.Status,
                a.Date,
            })
            .HasDatabaseName("IX_StudentAttendances_Student_Status_Date");

        // Class DefaultRiwaya
        modelBuilder
            .Entity<Class>()
            .HasOne(c => c.DefaultRiwaya)
            .WithMany()
            .HasForeignKey(c => c.DefaultRiwayaId)
            .OnDelete(DeleteBehavior.SetNull);

        // Contact Messages (public inquiries routed to SuperAdmin)
        modelBuilder.Entity<ContactMessage>(entity =>
        {
            entity
                .HasIndex(c => c.ReferenceId)
                .IsUnique()
                .HasDatabaseName("IX_ContactMessages_ReferenceId");

            entity
                .HasIndex(c => new { c.Status, c.CreatedAt })
                .HasDatabaseName("IX_ContactMessages_Status_CreatedAt");
        });

        // Apply modular EF Core IEntityTypeConfiguration classes (e.g., Points & Rewards)
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplySoftDeleteRules();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        ApplySoftDeleteRules();
        return base.SaveChanges();
    }

    private void ApplySoftDeleteRules()
    {
        // change tracker is a property of the DbContext that monitors all the entities in the context and that being modified.
        var entries = ChangeTracker
            .Entries<ISoftDeletable>()
            .Where(e => e.State == EntityState.Deleted);

        foreach (var entry in entries)
        {
            /*
            the state = entitystate.modified is used to indicate that the entity has been modified and
            should be updated in the database.
            because in case of deletion this will be stat = delete and will delete the recode from the db we want to avoid that
            and just update the isdeleted and deletedat fields so we will change the state to modified

            State = Modified
            IsDeleted = true
            DeletedAt = now
            */
            entry.State = EntityState.Modified;

            entry.CurrentValues["IsDeleted"] = true;
            entry.CurrentValues["DeletedAt"] = DateTime.UtcNow;
        }
    }
}

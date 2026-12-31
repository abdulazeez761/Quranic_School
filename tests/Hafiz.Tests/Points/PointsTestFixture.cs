using System;
using System.IO;
using System.Threading.Tasks;
using Hafiz.Application.Extensions;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Infrastructure.Repositories;
using Hafiz.Models;
using Hafiz.Models.enums;
using Hafiz.Repositories;
using Hafiz.Repositories.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Hafiz.Tests.Points;

/// <summary>
/// Real relational SQLite fixture exercising actual EF Core configurations, unique indexes,
/// transactions, repositories, and application services end-to-end.
/// </summary>
public sealed class PointsTestHost : IAsyncDisposable
{
    private readonly SqliteConnection? _inMemoryConnection;
    private readonly string? _tempDbPath;
    public ServiceProvider RootProvider { get; }
    public string ConnectionString { get; }
    public System.Collections.Concurrent.ConcurrentQueue<string> LoggedErrors { get; } = new();

    private PointsTestHost(
        ServiceProvider rootProvider,
        string connectionString,
        SqliteConnection? inMemoryConnection,
        string? tempDbPath,
        System.Collections.Concurrent.ConcurrentQueue<string> loggedErrors
    )
    {
        RootProvider = rootProvider;
        ConnectionString = connectionString;
        _inMemoryConnection = inMemoryConnection;
        _tempDbPath = tempDbPath;
        LoggedErrors = loggedErrors;
    }

    public static async Task<PointsTestHost> CreateInMemoryAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var errors = new System.Collections.Concurrent.ConcurrentQueue<string>();
        var provider = BuildProvider(options => options.UseSqlite(conn), errors);
        await InitializeSchemaAsync(provider);
        return new PointsTestHost(provider, conn.ConnectionString, conn, null, errors);
    }

    public static async Task<PointsTestHost> CreateFileBackedAsync()
    {
        var dbPath = Path.Combine(
            Path.GetTempPath(),
            $"hafiz-points-test-{Guid.NewGuid():N}.db"
        );
        var cs = $"Data Source={dbPath};Pooling=False;Default Timeout=5;";
        var errors = new System.Collections.Concurrent.ConcurrentQueue<string>();
        var provider = BuildProvider(options => options.UseSqlite(cs), errors);
        await InitializeSchemaAsync(provider);

        // Enable WAL mode + busy timeout so true parallel scopes contend cleanly like SQL Server
        await using (var conn = new SqliteConnection(cs))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000;";
            await cmd.ExecuteNonQueryAsync();
        }

        return new PointsTestHost(provider, cs, null, dbPath, errors);
    }

    public IServiceScope CreateScope() => RootProvider.CreateScope();

    public async Task<TestTenantSeed> SeedTenantAsync(
        string instituteName = "معهد النور",
        int studentCount = 1
    )
    {
        using var scope = CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var institute = new Institute
        {
            Id = Guid.NewGuid(),
            Name = instituteName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
        db.Institutes.Add(institute);

        var admin = new User
        {
            Id = Guid.NewGuid(),
            Username = $"admin_{Guid.NewGuid():N}"[..20],
            FirstName = "مدير",
            SecondName = "المركز",
            PhoneNumber = "0790000001",
            Email = $"admin-{Guid.NewGuid():N}@test.local",
            Password = "hashed-password",
            Role = UserRole.Admin,
            InstituteId = institute.Id,
        };
        db.Users.Add(admin);

        var teacherUser = new User
        {
            Id = Guid.NewGuid(),
            Username = $"teach_{Guid.NewGuid():N}"[..20],
            FirstName = "معلم",
            SecondName = "الحلقة",
            PhoneNumber = "0790000002",
            Email = $"teacher-{Guid.NewGuid():N}@test.local",
            Password = "hashed-password",
            Role = UserRole.Teacher,
            InstituteId = institute.Id,
        };
        var teacher = new Teacher { UserId = teacherUser.Id, TeacherInfo = teacherUser };
        db.Users.Add(teacherUser);
        db.Teachers.Add(teacher);

        var program = new StudyProgram
        {
            Id = Guid.NewGuid(),
            Name = "برنامج المتون العلمية",
            Type = ProgramType.Matn,
            InstituteId = institute.Id,
            IsActive = true,
        };
        db.StudyPrograms.Add(program);

        var cls = new Class
        {
            Id = Guid.NewGuid(),
            Name = "حلقة أبو بكر الصديق",
            Gender = Sex.male,
            InstituteId = institute.Id,
            StudyProgramId = program.Id,
            ClassTime = DateTime.UtcNow,
        };
        cls.Teachers.Add(teacher);
        db.Classes.Add(cls);

        var students = new System.Collections.Generic.List<Student>();
        for (int i = 1; i <= studentCount; i++)
        {
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = $"stu_{i}_{Guid.NewGuid():N}"[..20],
                FirstName = $"أحمد{i}",
                SecondName = $"العلي",
                PhoneNumber = $"07911111{i:00}",
                Email = $"student{i}-{Guid.NewGuid():N}@test.local",
                Password = "hashed-password",
                Role = UserRole.Student,
                InstituteId = institute.Id,
            };
            var student = new Student
            {
                UserId = user.Id,
                StudentInfo = user,
                ClassId = cls.Id,
                MemorizedJuz = 2,
                TajwidLevel = TajwidLevel.First,
                sex = Sex.male,
                DateOfBirth = new DateTime(2012, 1, 1),
            };
            cls.Students.Add(student);
            db.Users.Add(user);
            db.Students.Add(student);
            students.Add(student);
        }

        await db.SaveChangesAsync();

        var settingsService = scope.ServiceProvider.GetRequiredService<IPointsSettingsService>();
        var ruleService = scope.ServiceProvider.GetRequiredService<IPointsRuleService>();
        var seasonService = scope.ServiceProvider.GetRequiredService<IPointsSeasonService>();

        await settingsService.EnsureInitializedAsync(institute.Id);
        await ruleService.SeedDefaultRulesForInstituteAsync(institute.Id, admin.Id);
        var activeSeason = await seasonService.EnsureActiveSeasonAsync(institute.Id);

        return new TestTenantSeed(
            institute.Id,
            admin.Id,
            teacher.UserId,
            cls.Id,
            program.Id,
            activeSeason.Id,
            students
        );
    }

    private static ServiceProvider BuildProvider(
        Action<DbContextOptionsBuilder> configureDb,
        System.Collections.Concurrent.ConcurrentQueue<string> errorSink
    )
    {
        var services = new ServiceCollection();
        services.AddLogging(b =>
        {
            b.SetMinimumLevel(LogLevel.Warning);
            b.AddProvider(new ErrorCaptureLoggerProvider(errorSink));
        });
        services.AddMemoryCache();
        services.AddScoped<ApplicationDbContext>(_ =>
        {
            var builder = new DbContextOptionsBuilder<ApplicationDbContext>();
            configureDb(builder);
            return new SqliteTestApplicationDbContext(builder.Options);
        });

        // Register all Application services & evaluators
        services.AddApplication();

        // Register Infrastructure repositories required by Application services
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITeacherRepository, TeacherRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IParentRepository, ParentRepository>();
        services.AddScoped<IClassRepository, ClassRepository>();
        services.AddScoped<ITeacherAttendanceRepository, TeacherAttendanceRepository>();
        services.AddScoped<IStudentAttendanceRepository, StudentAttendanceRepository>();
        services.AddScoped<IWirdRepository, WirdRepository>();
        services.AddScoped<IParentNoteRepository, ParentNoteRepository>();
        services.AddScoped<IInstituteRepository, InstituteRepository>();
        services.AddScoped<IStudentRoutinePlanRepository, StudentRoutinePlanRepository>();
        services.AddScoped<IStudyProgramRepository, StudyProgramRepository>();
        services.AddScoped<IMatnRepository, MatnRepository>();
        services.AddScoped<IMatnAssignmentRepository, MatnAssignmentRepository>();
        services.AddScoped<IStudentMatnProgressRepository, StudentMatnProgressRepository>();
        services.AddScoped<ICertificateTemplateRepository, CertificateTemplateRepository>();
        services.AddScoped<ICertificateRepository, CertificateRepository>();
        services.AddScoped<IInstituteSettingsRepository, InstituteSettingsRepository>();
        services.AddScoped<IContactMessageRepository, ContactMessageRepository>();
        services.AddScoped<IQuranRiwayaRepository, QuranRiwayaRepository>();
        services.AddScoped<ISanadChainRepository, SanadChainRepository>();
        services.AddScoped<IStudentSanadTrackRepository, StudentSanadTrackRepository>();
        services.AddScoped<ISanadSessionRepository, SanadSessionRepository>();
        services.AddScoped<ISanadEvaluationRepository, SanadEvaluationRepository>();
        services.AddScoped<IStudentSanadRepository, StudentSanadRepository>();

        // Points & Rewards repositories
        services.AddScoped<IPointsSettingsRepository, PointsSettingsRepository>();
        services.AddScoped<IPointsRuleRepository, PointsRuleRepository>();
        services.AddScoped<IPointsLedgerRepository, PointsLedgerRepository>();
        services.AddScoped<IPointsSeasonRepository, PointsSeasonRepository>();
        services.AddScoped<IRewardRepository, RewardRepository>();
        services.AddScoped<IRewardRedemptionRepository, RewardRedemptionRepository>();

        return services.BuildServiceProvider();
    }

    private static async Task InitializeSchemaAsync(ServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await RootProvider.DisposeAsync();
        if (_inMemoryConnection != null)
            await _inMemoryConnection.DisposeAsync();
        if (_tempDbPath != null)
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                var p = _tempDbPath + suffix;
                if (File.Exists(p))
                {
                    try
                    {
                        File.Delete(p);
                    }
                    catch
                    {
                        // Ignore locked temp file cleanup
                    }
                }
            }
        }
    }
}

public sealed record TestTenantSeed(
    Guid InstituteId,
    Guid AdminId,
    Guid TeacherId,
    Guid ClassId,
    Guid StudyProgramId,
    Guid ActiveSeasonId,
    System.Collections.Generic.List<Student> Students
)
{
    public Guid PrimaryStudentId => Students[0].UserId;
}

/// <summary>
/// Test-only DbContext subclass adapting SQL Server's nvarchar(max) annotations to SQLite TEXT
/// without modifying any existing production domain entity.
/// </summary>
internal sealed class SqliteTestApplicationDbContext : ApplicationDbContext
{
    public SqliteTestApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                var columnType = property.GetColumnType();
                if (
                    columnType != null
                    && columnType.Contains("max", StringComparison.OrdinalIgnoreCase)
                )
                {
                    property.SetColumnType("TEXT");
                }
            }
        }
    }
}

internal sealed class ErrorCaptureLoggerProvider(
    System.Collections.Concurrent.ConcurrentQueue<string> sink
) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new ErrorCaptureLogger(categoryName, sink);
    public void Dispose() { }

    private sealed class ErrorCaptureLogger(
        string category,
        System.Collections.Concurrent.ConcurrentQueue<string> sink
    ) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            if (logLevel >= LogLevel.Error)
                sink.Enqueue($"{category}: {formatter(state, exception)} | {exception}");
        }
    }
}

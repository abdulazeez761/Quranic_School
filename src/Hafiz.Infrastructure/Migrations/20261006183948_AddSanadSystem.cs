using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hafiz.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSanadSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SanadActive",
                table: "StudentRoutinePlans",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "SanadAmount",
                table: "StudentRoutinePlans",
                type: "decimal(4,2)",
                precision: 4,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SanadEquivalentPages",
                table: "StudentRoutinePlans",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SanadUnit",
                table: "StudentRoutinePlans",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "DefaultRiwayaId",
                table: "Classes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "QuranRiwayas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Qiraah = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Rawi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Tariq = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    IsCompound = table.Column<bool>(type: "bit", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuranRiwayas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuranRiwayas_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SanadChains",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RiwayaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrackType = table.Column<int>(type: "int", nullable: false),
                    IjazaKind = table.Column<int>(type: "int", nullable: true),
                    RecitationMode = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    IsVerified = table.Column<bool>(type: "bit", nullable: false),
                    VerifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AttachmentUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SourceStudentSanadId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SanadChains", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SanadChains_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SanadChains_QuranRiwayas_RiwayaId",
                        column: x => x.RiwayaId,
                        principalTable: "QuranRiwayas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SanadChains_Teachers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "Teachers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SanadChains_Users_VerifiedBy",
                        column: x => x.VerifiedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SanadChainLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SanadChainId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    SheikhName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DeathYearHijri = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SanadChainLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SanadChainLinks_SanadChains_SanadChainId",
                        column: x => x.SanadChainId,
                        principalTable: "SanadChains",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudentSanadTracks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MujizTeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RiwayaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IntendedChainId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TrackType = table.Column<int>(type: "int", nullable: false),
                    RecitationMode = table.Column<int>(type: "int", nullable: false),
                    IjazaKind = table.Column<int>(type: "int", nullable: true),
                    Scope = table.Column<int>(type: "int", nullable: false),
                    FromJuz = table.Column<int>(type: "int", nullable: true),
                    ToJuz = table.Column<int>(type: "int", nullable: true),
                    TotalPages = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    CompletedPages = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    LastSurah = table.Column<int>(type: "int", nullable: true),
                    LastAyah = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PausedReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentSanadTracks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentSanadTracks_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSanadTracks_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSanadTracks_QuranRiwayas_RiwayaId",
                        column: x => x.RiwayaId,
                        principalTable: "QuranRiwayas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSanadTracks_SanadChains_IntendedChainId",
                        column: x => x.IntendedChainId,
                        principalTable: "SanadChains",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSanadTracks_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSanadTracks_Teachers_MujizTeacherId",
                        column: x => x.MujizTeacherId,
                        principalTable: "Teachers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SanadEvaluations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExaminerTeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Passed = table.Column<bool>(type: "bit", nullable: false),
                    CoveredRange = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SanadEvaluations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SanadEvaluations_StudentSanadTracks_TrackId",
                        column: x => x.TrackId,
                        principalTable: "StudentSanadTracks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SanadEvaluations_Teachers_ExaminerTeacherId",
                        column: x => x.ExaminerTeacherId,
                        principalTable: "Teachers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SanadSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    AmountUnit = table.Column<int>(type: "int", nullable: true),
                    EquivalentPages = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    FromSurah = table.Column<int>(type: "int", nullable: true),
                    FromAyah = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    ToSurah = table.Column<int>(type: "int", nullable: true),
                    ToAyah = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IsCompleted = table.Column<bool>(type: "bit", nullable: false),
                    IsUpcoming = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MajorMistakes = table.Column<int>(type: "int", nullable: false),
                    MinorMistakes = table.Column<int>(type: "int", nullable: false),
                    Prompts = table.Column<int>(type: "int", nullable: false),
                    Result = table.Column<int>(type: "int", nullable: false),
                    ContinuityOverrideReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SanadSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SanadSessions_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SanadSessions_StudentSanadTracks_TrackId",
                        column: x => x.TrackId,
                        principalTable: "StudentSanadTracks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SanadSessions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SanadSessions_Teachers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "Teachers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentSanads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<int>(type: "int", nullable: false),
                    TrackId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RiwayaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrackType = table.Column<int>(type: "int", nullable: false),
                    RecitationMode = table.Column<int>(type: "int", nullable: false),
                    IjazaKind = table.Column<int>(type: "int", nullable: true),
                    Scope = table.Column<int>(type: "int", nullable: false),
                    FromJuz = table.Column<int>(type: "int", nullable: true),
                    ToJuz = table.Column<int>(type: "int", nullable: true),
                    MujizTeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExternalMujizName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SanadChainId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ChainSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GrantedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GrantedAtHijri = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GrantPlace = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FinalScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    CertificateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RevokeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AttachmentUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentSanads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentSanads_Certificates_CertificateId",
                        column: x => x.CertificateId,
                        principalTable: "Certificates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_StudentSanads_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSanads_QuranRiwayas_RiwayaId",
                        column: x => x.RiwayaId,
                        principalTable: "QuranRiwayas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSanads_SanadChains_SanadChainId",
                        column: x => x.SanadChainId,
                        principalTable: "SanadChains",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSanads_StudentSanadTracks_TrackId",
                        column: x => x.TrackId,
                        principalTable: "StudentSanadTracks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_StudentSanads_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSanads_Teachers_MujizTeacherId",
                        column: x => x.MujizTeacherId,
                        principalTable: "Teachers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSanads_Users_RevokedBy",
                        column: x => x.RevokedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Classes_DefaultRiwayaId",
                table: "Classes",
                column: "DefaultRiwayaId");

            migrationBuilder.CreateIndex(
                name: "IX_QuranRiwayas_RiwayaComposite",
                table: "QuranRiwayas",
                columns: new[] { "InstituteId", "Qiraah", "Rawi", "Tariq" });

            migrationBuilder.CreateIndex(
                name: "IX_SanadChainLinks_Chain_Order",
                table: "SanadChainLinks",
                columns: new[] { "SanadChainId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SanadChains_InstituteId",
                table: "SanadChains",
                column: "InstituteId");

            migrationBuilder.CreateIndex(
                name: "IX_SanadChains_RiwayaId",
                table: "SanadChains",
                column: "RiwayaId");

            migrationBuilder.CreateIndex(
                name: "IX_SanadChains_TeacherId",
                table: "SanadChains",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_SanadChains_VerifiedBy",
                table: "SanadChains",
                column: "VerifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SanadEvaluations_ExaminerTeacherId",
                table: "SanadEvaluations",
                column: "ExaminerTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_SanadEvaluations_TrackId",
                table: "SanadEvaluations",
                column: "TrackId");

            migrationBuilder.CreateIndex(
                name: "IX_SanadSessions_Class_Date",
                table: "SanadSessions",
                columns: new[] { "ClassId", "AssignedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SanadSessions_StudentId",
                table: "SanadSessions",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_SanadSessions_TeacherId",
                table: "SanadSessions",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_SanadSessions_Track_Date",
                table: "SanadSessions",
                columns: new[] { "TrackId", "AssignedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanads_CertificateId",
                table: "StudentSanads",
                column: "CertificateId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanads_InstituteId",
                table: "StudentSanads",
                column: "InstituteId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanads_MujizTeacherId",
                table: "StudentSanads",
                column: "MujizTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanads_RevokedBy",
                table: "StudentSanads",
                column: "RevokedBy");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanads_RiwayaId",
                table: "StudentSanads",
                column: "RiwayaId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanads_SanadChainId",
                table: "StudentSanads",
                column: "SanadChainId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanads_Student_Riwaya",
                table: "StudentSanads",
                columns: new[] { "StudentId", "RiwayaId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanads_TrackId",
                table: "StudentSanads",
                column: "TrackId",
                unique: true,
                filter: "[TrackId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanadTracks_ClassId",
                table: "StudentSanadTracks",
                column: "ClassId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanadTracks_InstituteId",
                table: "StudentSanadTracks",
                column: "InstituteId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanadTracks_IntendedChainId",
                table: "StudentSanadTracks",
                column: "IntendedChainId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanadTracks_MujizTeacherId",
                table: "StudentSanadTracks",
                column: "MujizTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanadTracks_OpenTrack",
                table: "StudentSanadTracks",
                columns: new[] { "StudentId", "RiwayaId", "TrackType" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [Status] IN (1, 2, 3)");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSanadTracks_RiwayaId",
                table: "StudentSanadTracks",
                column: "RiwayaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Classes_QuranRiwayas_DefaultRiwayaId",
                table: "Classes",
                column: "DefaultRiwayaId",
                principalTable: "QuranRiwayas",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Classes_QuranRiwayas_DefaultRiwayaId",
                table: "Classes");

            migrationBuilder.DropTable(
                name: "SanadChainLinks");

            migrationBuilder.DropTable(
                name: "SanadEvaluations");

            migrationBuilder.DropTable(
                name: "SanadSessions");

            migrationBuilder.DropTable(
                name: "StudentSanads");

            migrationBuilder.DropTable(
                name: "StudentSanadTracks");

            migrationBuilder.DropTable(
                name: "SanadChains");

            migrationBuilder.DropTable(
                name: "QuranRiwayas");

            migrationBuilder.DropIndex(
                name: "IX_Classes_DefaultRiwayaId",
                table: "Classes");

            migrationBuilder.DropColumn(
                name: "SanadActive",
                table: "StudentRoutinePlans");

            migrationBuilder.DropColumn(
                name: "SanadAmount",
                table: "StudentRoutinePlans");

            migrationBuilder.DropColumn(
                name: "SanadEquivalentPages",
                table: "StudentRoutinePlans");

            migrationBuilder.DropColumn(
                name: "SanadUnit",
                table: "StudentRoutinePlans");

            migrationBuilder.DropColumn(
                name: "DefaultRiwayaId",
                table: "Classes");
        }
    }
}

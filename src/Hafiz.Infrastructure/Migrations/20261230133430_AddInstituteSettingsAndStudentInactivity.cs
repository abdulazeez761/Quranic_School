using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hafiz.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInstituteSettingsAndStudentInactivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudentAttendances_StudentId",
                table: "StudentAttendances");

            migrationBuilder.AddColumn<int>(
                name: "ArchiveReason",
                table: "Students",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RestoredAt",
                table: "Students",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "InstituteSettings",
                columns: table => new
                {
                    InstituteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentInactivity_AutoArchiveEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    StudentInactivity_ThresholdDays = table.Column<int>(type: "int", nullable: false, defaultValue: 30),
                    StudentInactivity_CountExcusedAsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    StudentInactivity_RequireRecordedAbsence = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    StudentInactivity_LastRunAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstituteSettings", x => x.InstituteId);
                    table.ForeignKey(
                        name: "FK_InstituteSettings_Institutes_InstituteId",
                        column: x => x.InstituteId,
                        principalTable: "Institutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttendances_Student_Status_Date",
                table: "StudentAttendances",
                columns: new[] { "StudentId", "Status", "Date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InstituteSettings");

            migrationBuilder.DropIndex(
                name: "IX_StudentAttendances_Student_Status_Date",
                table: "StudentAttendances");

            migrationBuilder.DropColumn(
                name: "ArchiveReason",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "RestoredAt",
                table: "Students");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttendances_StudentId",
                table: "StudentAttendances",
                column: "StudentId");
        }
    }
}

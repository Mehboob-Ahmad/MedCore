using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicHp.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountTypeDoctorPatientAndStandaloneConsultations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ConsultationAddendums_Users_AddedByDoctorId",
                schema: "clinical",
                table: "ConsultationAddendums");

            migrationBuilder.DropForeignKey(
                name: "FK_Consultations_Appointments_AppointmentId",
                schema: "clinical",
                table: "Consultations");

            migrationBuilder.DropIndex(
                name: "IX_Consultations_AppointmentId",
                schema: "clinical",
                table: "Consultations");

            migrationBuilder.DropIndex(
                name: "IX_Consultations_DoctorId",
                schema: "clinical",
                table: "Consultations");

            migrationBuilder.DropIndex(
                name: "IX_Consultations_PatientId",
                schema: "clinical",
                table: "Consultations");

            migrationBuilder.AddColumn<int>(
                name: "AccountType",
                schema: "core",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<Guid>(
                name: "AppointmentId",
                schema: "clinical",
                table: "Consultations",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<DateTime>(
                name: "ConsultationDate",
                schema: "clinical",
                table: "Consultations",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "NOW()");

            migrationBuilder.Sql("UPDATE clinical.\"Consultations\" SET \"ConsultationDate\" = \"CreatedAt\";");

            migrationBuilder.CreateTable(
                name: "DoctorPatients",
                schema: "clinical",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    DoctorId = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessSource = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorPatients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DoctorPatients_Users_DoctorId",
                        column: x => x.DoctorId,
                        principalSchema: "core",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DoctorPatients_Users_PatientId",
                        column: x => x.PatientId,
                        principalSchema: "core",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_AccountType",
                schema: "core",
                table: "Users",
                column: "AccountType");

            migrationBuilder.CreateIndex(
                name: "IX_Users_LastLoginAt",
                schema: "core",
                table: "Users",
                column: "LastLoginAt");

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_AppointmentId",
                schema: "clinical",
                table: "Consultations",
                column: "AppointmentId",
                unique: true,
                filter: "\"AppointmentId\" IS NOT NULL AND \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_DoctorId_PatientId",
                schema: "clinical",
                table: "Consultations",
                columns: new[] { "DoctorId", "PatientId" });

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_PatientId_ConsultationDate",
                schema: "clinical",
                table: "Consultations",
                columns: new[] { "PatientId", "ConsultationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorPatients_DoctorId_PatientId",
                schema: "clinical",
                table: "DoctorPatients",
                columns: new[] { "DoctorId", "PatientId" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_DoctorPatients_PatientId",
                schema: "clinical",
                table: "DoctorPatients",
                column: "PatientId");

            migrationBuilder.AddForeignKey(
                name: "FK_ConsultationAddendums_Users_AddedByDoctorId",
                schema: "clinical",
                table: "ConsultationAddendums",
                column: "AddedByDoctorId",
                principalSchema: "core",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Consultations_Appointments_AppointmentId",
                schema: "clinical",
                table: "Consultations",
                column: "AppointmentId",
                principalSchema: "clinical",
                principalTable: "Appointments",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ConsultationAddendums_Users_AddedByDoctorId",
                schema: "clinical",
                table: "ConsultationAddendums");

            migrationBuilder.DropForeignKey(
                name: "FK_Consultations_Appointments_AppointmentId",
                schema: "clinical",
                table: "Consultations");

            migrationBuilder.DropTable(
                name: "DoctorPatients",
                schema: "clinical");

            migrationBuilder.DropIndex(
                name: "IX_Users_AccountType",
                schema: "core",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_LastLoginAt",
                schema: "core",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Consultations_AppointmentId",
                schema: "clinical",
                table: "Consultations");

            migrationBuilder.DropIndex(
                name: "IX_Consultations_DoctorId_PatientId",
                schema: "clinical",
                table: "Consultations");

            migrationBuilder.DropIndex(
                name: "IX_Consultations_PatientId_ConsultationDate",
                schema: "clinical",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "AccountType",
                schema: "core",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ConsultationDate",
                schema: "clinical",
                table: "Consultations");

            migrationBuilder.AlterColumn<Guid>(
                name: "AppointmentId",
                schema: "clinical",
                table: "Consultations",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_AppointmentId",
                schema: "clinical",
                table: "Consultations",
                column: "AppointmentId",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_DoctorId",
                schema: "clinical",
                table: "Consultations",
                column: "DoctorId");

            migrationBuilder.CreateIndex(
                name: "IX_Consultations_PatientId",
                schema: "clinical",
                table: "Consultations",
                column: "PatientId");

            migrationBuilder.AddForeignKey(
                name: "FK_ConsultationAddendums_Users_AddedByDoctorId",
                schema: "clinical",
                table: "ConsultationAddendums",
                column: "AddedByDoctorId",
                principalSchema: "core",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Consultations_Appointments_AppointmentId",
                schema: "clinical",
                table: "Consultations",
                column: "AppointmentId",
                principalSchema: "clinical",
                principalTable: "Appointments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

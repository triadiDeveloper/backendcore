using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackendCore.Infrastructure.Migrations.Security
{
    /// <inheritdoc />
    public partial class AssuranceUpdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssurancePolicyVersion",
                schema: "Security",
                table: "Sessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AuthenticatedAt",
                schema: "Security",
                table: "Sessions",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<int>(
                name: "AuthenticationMethod",
                schema: "Security",
                table: "Sessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "DeviceId",
                schema: "Security",
                table: "Sessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRestricted",
                schema: "Security",
                table: "Sessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "TrustedIssuerAssurance",
                schema: "Security",
                table: "Sessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "UserVerified",
                schema: "Security",
                table: "Sessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Sessions_TenantId_UserId_Id",
                schema: "Security",
                table: "Sessions",
                columns: new[] { "TenantId", "UserId", "Id" });

            migrationBuilder.CreateTable(
                name: "Devices",
                schema: "Security",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PolicyVersion = table.Column<int>(type: "int", nullable: false),
                    KeyId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CredentialDigest = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Devices", x => x.Id);
                    table.UniqueConstraint("AK_Devices_TenantId_UserId_SessionId_Id", x => new { x.TenantId, x.UserId, x.SessionId, x.Id });
                    table.ForeignKey(
                        name: "FK_Devices_Sessions_TenantId_UserId_SessionId",
                        columns: x => new { x.TenantId, x.UserId, x.SessionId },
                        principalSchema: "Security",
                        principalTable: "Sessions",
                        principalColumns: new[] { "TenantId", "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PasskeyChallenges",
                schema: "Security",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PolicyVersion = table.Column<int>(type: "int", nullable: false),
                    Purpose = table.Column<int>(type: "int", nullable: false),
                    ResourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProtectedState = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ConsumedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PasskeyChallenges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PasskeyChallenges_Sessions_TenantId_UserId_SessionId",
                        columns: x => new { x.TenantId, x.UserId, x.SessionId },
                        principalSchema: "Security",
                        principalTable: "Sessions",
                        principalColumns: new[] { "TenantId", "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_TenantId_UserId_Id_DeviceId",
                schema: "Security",
                table: "Sessions",
                columns: new[] { "TenantId", "UserId", "Id", "DeviceId" });

            migrationBuilder.CreateIndex(
                name: "IX_Devices_TenantId_UserId_ExpiresAt",
                schema: "Security",
                table: "Devices",
                columns: new[] { "TenantId", "UserId", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Devices_TenantId_UserId_SessionId_CredentialDigest",
                schema: "Security",
                table: "Devices",
                columns: new[] { "TenantId", "UserId", "SessionId", "CredentialDigest" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PasskeyChallenges_TenantId_UserId_SessionId_CreatedAt",
                schema: "Security",
                table: "PasskeyChallenges",
                columns: new[] { "TenantId", "UserId", "SessionId", "CreatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Sessions_Devices_TenantId_UserId_Id_DeviceId",
                schema: "Security",
                table: "Sessions",
                columns: new[] { "TenantId", "UserId", "Id", "DeviceId" },
                principalSchema: "Security",
                principalTable: "Devices",
                principalColumns: new[] { "TenantId", "UserId", "SessionId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sessions_Devices_TenantId_UserId_Id_DeviceId",
                schema: "Security",
                table: "Sessions");

            migrationBuilder.DropTable(
                name: "Devices",
                schema: "Security");

            migrationBuilder.DropTable(
                name: "PasskeyChallenges",
                schema: "Security");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Sessions_TenantId_UserId_Id",
                schema: "Security",
                table: "Sessions");

            migrationBuilder.DropIndex(
                name: "IX_Sessions_TenantId_UserId_Id_DeviceId",
                schema: "Security",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "AssurancePolicyVersion",
                schema: "Security",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "AuthenticatedAt",
                schema: "Security",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "AuthenticationMethod",
                schema: "Security",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "DeviceId",
                schema: "Security",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "IsRestricted",
                schema: "Security",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "TrustedIssuerAssurance",
                schema: "Security",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "UserVerified",
                schema: "Security",
                table: "Sessions");
        }
    }
}

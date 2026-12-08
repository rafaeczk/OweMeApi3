using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OweMe.Modules.Ledger.Core.DAL.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ledger");

            migrationBuilder.CreateTable(
                name: "Entries",
                schema: "ledger",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EntryRevisions",
                schema: "ledger",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    PayerMemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Archived = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    AuthorAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntryRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EntryRevisions_Entries_EntryId",
                        column: x => x.EntryId,
                        principalSchema: "ledger",
                        principalTable: "Entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EntryLines",
                schema: "ledger",
                columns: table => new
                {
                    RevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginalAmount = table.Column<long>(type: "bigint", nullable: false),
                    AmountPln = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntryLines", x => new { x.RevisionId, x.MemberId });
                    table.CheckConstraint("CK_EntryLines_AmountPln_Positive", "\"AmountPln\" > 0");
                    table.CheckConstraint("CK_EntryLines_OriginalAmount_Positive", "\"OriginalAmount\" > 0");
                    table.ForeignKey(
                        name: "FK_EntryLines_EntryRevisions_RevisionId",
                        column: x => x.RevisionId,
                        principalSchema: "ledger",
                        principalTable: "EntryRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Entries_GroupId_IdempotencyKey",
                schema: "ledger",
                table: "Entries",
                columns: new[] { "GroupId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntryRevisions_EntryId_Version",
                schema: "ledger",
                table: "EntryRevisions",
                columns: new[] { "EntryId", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EntryLines",
                schema: "ledger");

            migrationBuilder.DropTable(
                name: "EntryRevisions",
                schema: "ledger");

            migrationBuilder.DropTable(
                name: "Entries",
                schema: "ledger");
        }
    }
}

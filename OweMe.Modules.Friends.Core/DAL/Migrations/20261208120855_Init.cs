using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OweMe.Modules.Friends.Core.DAL.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "friends");

            migrationBuilder.CreateTable(
                name: "Accounts",
                schema: "friends",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                schema: "friends",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "text", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProcessedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Friendships",
                schema: "friends",
                columns: table => new
                {
                    AccountAId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountBId = table.Column<Guid>(type: "uuid", nullable: false),
                    DirectGroupId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Friendships", x => new { x.AccountAId, x.AccountBId });
                    table.ForeignKey(
                        name: "FK_Friendships_Accounts_AccountAId",
                        column: x => x.AccountAId,
                        principalSchema: "friends",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Friendships_Accounts_AccountBId",
                        column: x => x.AccountBId,
                        principalSchema: "friends",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_Email",
                schema: "friends",
                table: "Accounts",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Friendships_AccountBId",
                schema: "friends",
                table: "Friendships",
                column: "AccountBId");

            migrationBuilder.CreateIndex(
                name: "IX_Friendships_DirectGroupId",
                schema: "friends",
                table: "Friendships",
                column: "DirectGroupId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Friendships",
                schema: "friends");

            migrationBuilder.DropTable(
                name: "OutboxMessages",
                schema: "friends");

            migrationBuilder.DropTable(
                name: "Accounts",
                schema: "friends");
        }
    }
}

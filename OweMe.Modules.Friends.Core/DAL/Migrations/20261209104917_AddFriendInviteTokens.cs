using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OweMe.Modules.Friends.Core.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddFriendInviteTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FriendInviteTokens",
                schema: "friends",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IssuerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FriendInviteTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FriendInviteTokens_Accounts_IssuerAccountId",
                        column: x => x.IssuerAccountId,
                        principalSchema: "friends",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FriendInviteTokens_IssuerAccountId",
                schema: "friends",
                table: "FriendInviteTokens",
                column: "IssuerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_FriendInviteTokens_TokenHash",
                schema: "friends",
                table: "FriendInviteTokens",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FriendInviteTokens",
                schema: "friends");
        }
    }
}

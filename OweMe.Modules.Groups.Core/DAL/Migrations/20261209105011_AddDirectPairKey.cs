using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OweMe.Modules.Groups.Core.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddDirectPairKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DirectPairKey",
                schema: "groups",
                table: "Groups",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Groups_DirectPairKey",
                schema: "groups",
                table: "Groups",
                column: "DirectPairKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Groups_DirectPairKey",
                schema: "groups",
                table: "Groups");

            migrationBuilder.DropColumn(
                name: "DirectPairKey",
                schema: "groups",
                table: "Groups");
        }
    }
}

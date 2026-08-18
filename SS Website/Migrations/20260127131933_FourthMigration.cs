using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SS_Website.Migrations
{
    /// <inheritdoc />
    public partial class FourthMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UpdatedOn",
                table: "Topics",
                newName: "EditedOn");

            migrationBuilder.AddColumn<string>(
                name: "EditReason",
                table: "Topics",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "EditedByUserId",
                table: "Topics",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsEdited",
                table: "Topics",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EditReason",
                table: "Topics");

            migrationBuilder.DropColumn(
                name: "EditedByUserId",
                table: "Topics");

            migrationBuilder.DropColumn(
                name: "IsEdited",
                table: "Topics");

            migrationBuilder.RenameColumn(
                name: "EditedOn",
                table: "Topics",
                newName: "UpdatedOn");
        }
    }
}

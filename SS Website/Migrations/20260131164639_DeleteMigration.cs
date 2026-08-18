using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SS_Website.Migrations
{
    /// <inheritdoc />
    public partial class DeleteMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsEdited",
                table: "Topics");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "Topics",
                newName: "DeletedOn");

            migrationBuilder.RenameColumn(
                name: "DeletedAt",
                table: "Reply",
                newName: "DeletedOn");

            migrationBuilder.AddColumn<string>(
                name: "DeletedByUserId",
                table: "Topics",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeletedByUserId",
                table: "Reply",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "Topics");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "Reply");

            migrationBuilder.RenameColumn(
                name: "DeletedOn",
                table: "Topics",
                newName: "DeletedAt");

            migrationBuilder.RenameColumn(
                name: "DeletedOn",
                table: "Reply",
                newName: "DeletedAt");

            migrationBuilder.AddColumn<bool>(
                name: "IsEdited",
                table: "Topics",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}

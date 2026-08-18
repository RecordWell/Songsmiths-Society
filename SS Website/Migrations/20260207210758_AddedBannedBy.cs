using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SS_Website.Migrations
{
    /// <inheritdoc />
    public partial class AddedBannedBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IsBannedBy",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsBannedBy",
                table: "AspNetUsers");
        }
    }
}

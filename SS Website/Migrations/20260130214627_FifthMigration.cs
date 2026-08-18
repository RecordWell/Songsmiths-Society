using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SS_Website.Migrations
{
    /// <inheritdoc />
    public partial class FifthMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReplyAttachmentModel_Reply_ReplyId",
                table: "ReplyAttachmentModel");

            migrationBuilder.DropForeignKey(
                name: "FK_TopicAttachmentModel_Topics_TopicId",
                table: "TopicAttachmentModel");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TopicAttachmentModel",
                table: "TopicAttachmentModel");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ReplyAttachmentModel",
                table: "ReplyAttachmentModel");

            migrationBuilder.RenameTable(
                name: "TopicAttachmentModel",
                newName: "TopicAttachments");

            migrationBuilder.RenameTable(
                name: "ReplyAttachmentModel",
                newName: "ReplyAttachments");

            migrationBuilder.RenameIndex(
                name: "IX_TopicAttachmentModel_TopicId",
                table: "TopicAttachments",
                newName: "IX_TopicAttachments_TopicId");

            migrationBuilder.RenameIndex(
                name: "IX_ReplyAttachmentModel_ReplyId",
                table: "ReplyAttachments",
                newName: "IX_ReplyAttachments_ReplyId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TopicAttachments",
                table: "TopicAttachments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ReplyAttachments",
                table: "ReplyAttachments",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ReplyAttachments_Reply_ReplyId",
                table: "ReplyAttachments",
                column: "ReplyId",
                principalTable: "Reply",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TopicAttachments_Topics_TopicId",
                table: "TopicAttachments",
                column: "TopicId",
                principalTable: "Topics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReplyAttachments_Reply_ReplyId",
                table: "ReplyAttachments");

            migrationBuilder.DropForeignKey(
                name: "FK_TopicAttachments_Topics_TopicId",
                table: "TopicAttachments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TopicAttachments",
                table: "TopicAttachments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ReplyAttachments",
                table: "ReplyAttachments");

            migrationBuilder.RenameTable(
                name: "TopicAttachments",
                newName: "TopicAttachmentModel");

            migrationBuilder.RenameTable(
                name: "ReplyAttachments",
                newName: "ReplyAttachmentModel");

            migrationBuilder.RenameIndex(
                name: "IX_TopicAttachments_TopicId",
                table: "TopicAttachmentModel",
                newName: "IX_TopicAttachmentModel_TopicId");

            migrationBuilder.RenameIndex(
                name: "IX_ReplyAttachments_ReplyId",
                table: "ReplyAttachmentModel",
                newName: "IX_ReplyAttachmentModel_ReplyId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TopicAttachmentModel",
                table: "TopicAttachmentModel",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ReplyAttachmentModel",
                table: "ReplyAttachmentModel",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ReplyAttachmentModel_Reply_ReplyId",
                table: "ReplyAttachmentModel",
                column: "ReplyId",
                principalTable: "Reply",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TopicAttachmentModel_Topics_TopicId",
                table: "TopicAttachmentModel",
                column: "TopicId",
                principalTable: "Topics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

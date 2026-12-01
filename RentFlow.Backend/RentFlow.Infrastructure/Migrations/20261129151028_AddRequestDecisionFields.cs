using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RentFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRequestDecisionFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RespondedById",
                table: "Requests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponseNote",
                table: "Requests",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Requests",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Requests_RespondedById",
                table: "Requests",
                column: "RespondedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Requests_Users_RespondedById",
                table: "Requests",
                column: "RespondedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Requests_Users_RespondedById",
                table: "Requests");

            migrationBuilder.DropIndex(
                name: "IX_Requests_RespondedById",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "RespondedById",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "ResponseNote",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Requests");
        }
    }
}

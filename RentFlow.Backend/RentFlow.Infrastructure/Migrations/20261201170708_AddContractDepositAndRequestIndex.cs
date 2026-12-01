using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RentFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddContractDepositAndRequestIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Requests_RequestId",
                table: "Contracts");

            migrationBuilder.DropIndex(
                name: "IX_Contracts_RequestId",
                table: "Contracts");

            migrationBuilder.AddColumn<decimal>(
                name: "Deposit",
                table: "Contracts",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contracts_RequestId",
                table: "Contracts",
                column: "RequestId",
                unique: true,
                filter: "[Status] <> 'Terminated' AND [IsDeleted] = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Requests_RequestId",
                table: "Contracts",
                column: "RequestId",
                principalTable: "Requests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Requests_RequestId",
                table: "Contracts");

            migrationBuilder.DropIndex(
                name: "IX_Contracts_RequestId",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "Deposit",
                table: "Contracts");

            migrationBuilder.CreateIndex(
                name: "IX_Contracts_RequestId",
                table: "Contracts",
                column: "RequestId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Requests_RequestId",
                table: "Contracts",
                column: "RequestId",
                principalTable: "Requests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}

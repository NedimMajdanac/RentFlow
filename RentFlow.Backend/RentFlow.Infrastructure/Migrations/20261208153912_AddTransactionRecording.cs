using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RentFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionRecording : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transactions_ContractId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_RecordedById",
                table: "Transactions");

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                table: "Transactions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Method",
                table: "Transactions",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "Transactions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PaymentDate",
                table: "Transactions",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<string>(
                name: "Purpose",
                table: "Transactions",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ResolutionNote",
                table: "Transactions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResolvedById",
                table: "Transactions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Contracts",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.Sql(@"
                UPDATE t SET t.Purpose = CASE
                    WHEN t.InstallmentId IS NOT NULL THEN 'Rent'
                    WHEN c.ContractType = 'Sale' THEN 'Sale'
                    ELSE 'Other' END
                FROM Transactions t JOIN Contracts c ON c.Id = t.ContractId");

            migrationBuilder.Sql(@"
                UPDATE Transactions SET
                    Method = 'BankTransfer',
                    PaymentDate = CONVERT(date, COALESCE(ExecutedAtUtc, CreatedAtUtc))");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ContractId_PaymentDate",
                table: "Transactions",
                columns: new[] { "ContractId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_RecordedById_IdempotencyKey",
                table: "Transactions",
                columns: new[] { "RecordedById", "IdempotencyKey" },
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ResolvedById",
                table: "Transactions",
                column: "ResolvedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Users_ResolvedById",
                table: "Transactions",
                column: "ResolvedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Users_ResolvedById",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_ContractId_PaymentDate",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_RecordedById_IdempotencyKey",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_ResolvedById",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "Method",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "PaymentDate",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "Purpose",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ResolutionNote",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ResolvedById",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Contracts");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ContractId",
                table: "Transactions",
                column: "ContractId");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_RecordedById",
                table: "Transactions",
                column: "RecordedById");
        }
    }
}

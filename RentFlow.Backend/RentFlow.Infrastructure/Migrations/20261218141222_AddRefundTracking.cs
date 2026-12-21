using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RentFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRefundTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Refunds_CreatedById",
                table: "Refunds");

            migrationBuilder.AddColumn<string>(
                name: "BaseCurrencyCode",
                table: "Refunds",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "ContractAmount",
                table: "Refunds",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExecutedAtUtc",
                table: "Refunds",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                table: "Refunds",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RateValidFromUtc",
                table: "Refunds",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "RefundDate",
                table: "Refunds",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<decimal>(
                name: "RefundRateToBase",
                table: "Refunds",
                type: "decimal(28,12)",
                precision: 28,
                scale: 12,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionNote",
                table: "Refunds",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResolvedById",
                table: "Refunds",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RoundingRuleVersion",
                table: "Refunds",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "SourceRateToBase",
                table: "Refunds",
                type: "decimal(28,12)",
                precision: 28,
                scale: 12,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Refunds",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "TransactionAmount",
                table: "Refunds",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql(@"
                UPDATE r SET
                    r.Status = 'Completed',
                    r.RefundDate = CONVERT(date, r.CreatedAtUtc),
                    r.ResolvedById = r.CreatedById,
                    r.ExecutedAtUtc = r.CreatedAtUtc,
                    r.TransactionAmount = CASE WHEN r.CurrencyId = t.PaidCurrencyId THEN r.Amount
                                               ELSE ROUND(r.Amount / NULLIF(r.AppliedRate, 0), 2) END,
                    r.ContractAmount = ROUND(
                        CASE WHEN r.CurrencyId = t.PaidCurrencyId THEN r.Amount
                             ELSE r.Amount / NULLIF(r.AppliedRate, 0) END * t.OriginalAmount / NULLIF(t.PaidAmount, 0), 2)
                FROM Refunds r JOIN Transactions t ON t.Id = r.TransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_CreatedById_IdempotencyKey",
                table: "Refunds",
                columns: new[] { "CreatedById", "IdempotencyKey" },
                unique: true,
                filter: "[IdempotencyKey] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_RefundDate",
                table: "Refunds",
                column: "RefundDate");

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_ResolvedById",
                table: "Refunds",
                column: "ResolvedById");

            migrationBuilder.AddForeignKey(
                name: "FK_Refunds_Users_ResolvedById",
                table: "Refunds",
                column: "ResolvedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Refunds_Users_ResolvedById",
                table: "Refunds");

            migrationBuilder.DropIndex(
                name: "IX_Refunds_CreatedById_IdempotencyKey",
                table: "Refunds");

            migrationBuilder.DropIndex(
                name: "IX_Refunds_RefundDate",
                table: "Refunds");

            migrationBuilder.DropIndex(
                name: "IX_Refunds_ResolvedById",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "BaseCurrencyCode",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "ContractAmount",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "ExecutedAtUtc",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "RateValidFromUtc",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "RefundDate",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "RefundRateToBase",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "ResolutionNote",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "ResolvedById",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "RoundingRuleVersion",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "SourceRateToBase",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Refunds");

            migrationBuilder.DropColumn(
                name: "TransactionAmount",
                table: "Refunds");

            migrationBuilder.CreateIndex(
                name: "IX_Refunds_CreatedById",
                table: "Refunds",
                column: "CreatedById");
        }
    }
}

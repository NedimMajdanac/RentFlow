using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RentFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionConversionSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BaseCurrencyCode",
                table: "Transactions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "OriginalRateToBase",
                table: "Transactions",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidRateToBase",
                table: "Transactions",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "RateValidFromUtc",
                table: "Transactions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RoundingRuleVersion",
                table: "Transactions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Legacy rows: the rates come from the rate row that was referenced when the payment was recorded.
            // This is the best information available for them; new payments store their own copy.
            migrationBuilder.Sql(@"
                UPDATE t SET
                    t.OriginalRateToBase = CASE WHEN oc.Code = 'BAM' THEN 1 ELSE er.RateToBase END,
                    t.PaidRateToBase     = CASE WHEN pc.Code = 'BAM' THEN 1 ELSE er.RateToBase END,
                    t.RateValidFromUtc   = er.ValidFromUtc
                FROM Transactions t
                JOIN Currencies oc ON oc.Id = t.OriginalCurrencyId
                JOIN Currencies pc ON pc.Id = t.PaidCurrencyId
                JOIN ExchangeRates er ON er.Id = t.ExchangeRateId
                WHERE t.OriginalCurrencyId <> t.PaidCurrencyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BaseCurrencyCode",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "OriginalRateToBase",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "PaidRateToBase",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "RateValidFromUtc",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "RoundingRuleVersion",
                table: "Transactions");
        }
    }
}

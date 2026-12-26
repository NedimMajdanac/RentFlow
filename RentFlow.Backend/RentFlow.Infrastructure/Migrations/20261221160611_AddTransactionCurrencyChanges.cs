using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RentFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionCurrencyChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TransactionCurrencyChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransactionId = table.Column<int>(type: "int", nullable: false),
                    ChangedById = table.Column<int>(type: "int", nullable: false),
                    PreviousPaidCurrencyId = table.Column<int>(type: "int", nullable: false),
                    PreviousPaidAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PreviousAppliedRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PreviousPaidRateToBase = table.Column<decimal>(type: "decimal(28,12)", precision: 28, scale: 12, nullable: false),
                    NewPaidCurrencyId = table.Column<int>(type: "int", nullable: false),
                    NewPaidAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NewAppliedRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    NewPaidRateToBase = table.Column<decimal>(type: "decimal(28,12)", precision: 28, scale: 12, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransactionCurrencyChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransactionCurrencyChanges_Currencies_NewPaidCurrencyId",
                        column: x => x.NewPaidCurrencyId,
                        principalTable: "Currencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransactionCurrencyChanges_Currencies_PreviousPaidCurrencyId",
                        column: x => x.PreviousPaidCurrencyId,
                        principalTable: "Currencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransactionCurrencyChanges_Transactions_TransactionId",
                        column: x => x.TransactionId,
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransactionCurrencyChanges_Users_ChangedById",
                        column: x => x.ChangedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TransactionCurrencyChanges_ChangedById",
                table: "TransactionCurrencyChanges",
                column: "ChangedById");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionCurrencyChanges_NewPaidCurrencyId",
                table: "TransactionCurrencyChanges",
                column: "NewPaidCurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionCurrencyChanges_PreviousPaidCurrencyId",
                table: "TransactionCurrencyChanges",
                column: "PreviousPaidCurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionCurrencyChanges_TransactionId",
                table: "TransactionCurrencyChanges",
                column: "TransactionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TransactionCurrencyChanges");
        }
    }
}

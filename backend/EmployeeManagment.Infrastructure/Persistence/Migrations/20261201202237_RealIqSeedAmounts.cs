using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeManagment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RealIqSeedAmounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "LateDeductionRules",
                keyColumn: "RuleId",
                keyValue: 1,
                column: "DeductionAmount",
                value: 5000m);

            migrationBuilder.UpdateData(
                table: "LateDeductionRules",
                keyColumn: "RuleId",
                keyValue: 2,
                column: "DeductionAmount",
                value: 10000m);

            migrationBuilder.UpdateData(
                table: "LateDeductionRules",
                keyColumn: "RuleId",
                keyValue: 3,
                column: "DeductionAmount",
                value: 15000m);

            migrationBuilder.UpdateData(
                table: "LateDeductionRules",
                keyColumn: "RuleId",
                keyValue: 4,
                column: "DeductionAmount",
                value: 20000m);

            migrationBuilder.UpdateData(
                table: "SystemSettings",
                keyColumn: "SettingsId",
                keyValue: 1,
                columns: new[] { "DefaultLateDeductionAmount", "DefaultOvertimeHourAmount" },
                values: new object[] { 5000m, 5000m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "LateDeductionRules",
                keyColumn: "RuleId",
                keyValue: 1,
                column: "DeductionAmount",
                value: 5m);

            migrationBuilder.UpdateData(
                table: "LateDeductionRules",
                keyColumn: "RuleId",
                keyValue: 2,
                column: "DeductionAmount",
                value: 10m);

            migrationBuilder.UpdateData(
                table: "LateDeductionRules",
                keyColumn: "RuleId",
                keyValue: 3,
                column: "DeductionAmount",
                value: 15m);

            migrationBuilder.UpdateData(
                table: "LateDeductionRules",
                keyColumn: "RuleId",
                keyValue: 4,
                column: "DeductionAmount",
                value: 20m);

            migrationBuilder.UpdateData(
                table: "SystemSettings",
                keyColumn: "SettingsId",
                keyValue: 1,
                columns: new[] { "DefaultLateDeductionAmount", "DefaultOvertimeHourAmount" },
                values: new object[] { 5m, 5m });
        }
    }
}

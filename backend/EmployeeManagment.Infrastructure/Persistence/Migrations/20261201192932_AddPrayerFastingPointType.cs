using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeManagment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPrayerFastingPointType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "PointTypeDefinitions",
                columns: new[] { "PointTypeId", "Category", "DefaultValue", "Description", "Effect", "IsActive", "Name" },
                values: new object[] { 5, 0, 1, "نقاط تقييم الصلاة والصيام", 0, true, "الصلاة والصيام" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "PointTypeDefinitions",
                keyColumn: "PointTypeId",
                keyValue: 5);
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SatisfactoryLedger.Catalog.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenamePumpDesignHeadLift : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "head_lift_metres",
                schema: "catalog",
                table: "pumps",
                newName: "design_head_lift_metres");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "design_head_lift_metres",
                schema: "catalog",
                table: "pumps",
                newName: "head_lift_metres");
        }
    }
}

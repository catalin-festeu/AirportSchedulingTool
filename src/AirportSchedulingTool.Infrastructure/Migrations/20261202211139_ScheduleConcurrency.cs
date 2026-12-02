using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirportSchedulingTool.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ScheduleConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PostgreSQL already provides xmin on every row.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The xmin system column belongs to PostgreSQL.
        }
    }
}

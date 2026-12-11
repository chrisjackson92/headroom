using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Headroom.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSkippedJobStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_job_runs_status",
                table: "job_runs");

            migrationBuilder.AddCheckConstraint(
                name: "ck_job_runs_status",
                table: "job_runs",
                sql: "status IN ('running', 'succeeded', 'failed', 'skipped')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The old constraint has no 'skipped'; before it existed, skipped runs were stored as succeeded
            // (their detail still says outcome "skipped"), so that is what they go back to.
            migrationBuilder.Sql("UPDATE job_runs SET status = 'succeeded' WHERE status = 'skipped'");

            migrationBuilder.DropCheckConstraint(
                name: "ck_job_runs_status",
                table: "job_runs");

            migrationBuilder.AddCheckConstraint(
                name: "ck_job_runs_status",
                table: "job_runs",
                sql: "status IN ('running', 'succeeded', 'failed')");
        }
    }
}

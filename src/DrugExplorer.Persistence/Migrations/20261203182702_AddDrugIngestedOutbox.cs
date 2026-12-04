using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DrugExplorer.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDrugIngestedOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DrugIngestedOutboxMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorrelationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DrugKey = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DrugIngestedOutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DrugIngestedOutboxMessages_PublishedAtUtc",
                table: "DrugIngestedOutboxMessages",
                column: "PublishedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DrugIngestedOutboxMessages");
        }
    }
}

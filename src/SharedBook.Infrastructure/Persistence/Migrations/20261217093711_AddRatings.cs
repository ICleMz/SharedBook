using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedBook.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261217093711_AddRatings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Rating",
            table: "Readings",
            type: "int",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Rating",
            table: "Readings");
    }
}

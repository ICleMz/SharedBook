using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedBook.Infrastructure.Persistence.Migrations;

/// <summary>
/// Les modes de lecture : celui de chaque lecture, et celui que chaque lecteur choisit pour ses nouveaux livres.
/// </summary>
/// <remarks>
/// Les lignes qui existent déjà passent en Repères (« Landmarks »), le mode par défaut. La valeur par défaut
/// générée par EF (une chaîne vide) ne correspondrait à aucun mode, et la lecture de ces lignes échouerait.
/// </remarks>
public partial class _20261217084916_AddReadingModes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "DefaultReadingMode",
            table: "Users",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Landmarks");

        migrationBuilder.AddColumn<string>(
            name: "Mode",
            table: "Readings",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Landmarks");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DefaultReadingMode",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "Mode",
            table: "Readings");
    }
}

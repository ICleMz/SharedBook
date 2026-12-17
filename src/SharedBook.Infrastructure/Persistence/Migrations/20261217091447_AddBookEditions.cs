using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedBook.Infrastructure.Persistence.Migrations;

/// <summary>
/// Un livre devient une œuvre : ses éditions (une par ISBN) passent dans leur propre table,
/// et le livre gagne l'identifiant de son œuvre.
/// </summary>
/// <remarks>
/// La migration générée par EF supprimait la colonne Isbn avant de créer la table des éditions : les ISBN déjà
/// enregistrés auraient été perdus. Ici, la table est créée d'abord, et chaque ISBN y devient la première édition
/// de son livre. Les livres existants n'ont pas d'œuvre connue : ils restent des livres à part entière.
/// </remarks>
public partial class _20261217091447_AddBookEditions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "BookEditions",
            columns: table => new
            {
                Isbn = table.Column<string>(type: "varchar(13)", unicode: false, maxLength: 13, nullable: false),
                BookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BookEditions", x => x.Isbn);
                table.ForeignKey(
                    name: "FK_BookEditions_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_BookEditions_BookId",
            table: "BookEditions",
            column: "BookId");

        migrationBuilder.Sql(
            "INSERT INTO [BookEditions] ([Isbn], [BookId]) SELECT [Isbn], [Id] FROM [Books] WHERE [Isbn] IS NOT NULL;");

        migrationBuilder.DropIndex(
            name: "IX_Books_Isbn",
            table: "Books");

        migrationBuilder.DropColumn(
            name: "Isbn",
            table: "Books");

        migrationBuilder.AddColumn<string>(
            name: "WorkKey",
            table: "Books",
            type: "varchar(20)",
            unicode: false,
            maxLength: 20,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Books_WorkKey",
            table: "Books",
            column: "WorkKey",
            unique: true,
            filter: "[WorkKey] IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Books_WorkKey",
            table: "Books");

        migrationBuilder.DropColumn(
            name: "WorkKey",
            table: "Books");

        migrationBuilder.AddColumn<string>(
            name: "Isbn",
            table: "Books",
            type: "varchar(13)",
            unicode: false,
            maxLength: 13,
            nullable: true);

        // Retour en arrière : un livre ne garde qu'une de ses éditions (la plus petite, pour être déterministe).
        migrationBuilder.Sql(
            """
            UPDATE [Books] SET [Isbn] = (SELECT MIN([Isbn]) FROM [BookEditions] WHERE [BookEditions].[BookId] = [Books].[Id]);
            """);

        migrationBuilder.CreateIndex(
            name: "IX_Books_Isbn",
            table: "Books",
            column: "Isbn",
            unique: true,
            filter: "[Isbn] IS NOT NULL");

        migrationBuilder.DropTable(
            name: "BookEditions");
    }
}

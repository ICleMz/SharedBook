using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedBook.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216142301_AddFriendCodes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "FriendCode",
            table: "Users",
            type: "char(9)",
            unicode: false,
            fixedLength: true,
            maxLength: 9,
            nullable: false,
            defaultValue: "");

        // Écrit à la main : les utilisateurs déjà inscrits reçoivent chacun un code tiré au hasard,
        // avec le même alphabet que FriendCode (recopié ici : une migration ne doit pas changer après coup).
        // Sans cela, ils auraient tous le même code vide, et l'index unique ci-dessous serait refusé.
        const string randomCharacter = "SUBSTRING(@alphabet, ABS(CHECKSUM(NEWID())) % 31 + 1, 1)";
        var fourCharacters = string.Join(" + ", Enumerable.Repeat(randomCharacter, 4));
        migrationBuilder.Sql(
            "DECLARE @alphabet char(31) = '23456789ABCDEFGHJKMNPQRSTUVWXYZ'; "
            + $"UPDATE [Users] SET [FriendCode] = {fourCharacters} + '-' + {fourCharacters} WHERE [FriendCode] = '';");

        migrationBuilder.CreateIndex(
            name: "IX_Users_FriendCode",
            table: "Users",
            column: "FriendCode",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Users_FriendCode",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "FriendCode",
            table: "Users");
    }
}

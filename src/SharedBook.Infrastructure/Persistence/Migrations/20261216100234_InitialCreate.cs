using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedBook.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216100234_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Books",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Title = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Authors = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Isbn = table.Column<string>(type: "varchar(13)", unicode: false, maxLength: 13, nullable: true),
                Summary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CoverUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Books", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DisplayName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                DefaultVisibility = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Friendships",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RequesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AddresseeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                RequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                AcceptedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Friendships", x => x.Id);
                table.CheckConstraint("CK_Friendships_NotSelf", "[RequesterId] <> [AddresseeId]");
                table.ForeignKey(
                    name: "FK_Friendships_Users_AddresseeId",
                    column: x => x.AddresseeId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Friendships_Users_RequesterId",
                    column: x => x.RequesterId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Reactions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Chapter = table.Column<int>(type: "int", nullable: false),
                Content = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                Visibility = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reactions", x => x.Id);
                table.ForeignKey(
                    name: "FK_Reactions_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reactions_Users_AuthorId",
                    column: x => x.AuthorId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Readings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                LastFinishedChapter = table.Column<int>(type: "int", nullable: false),
                FinishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Readings", x => x.Id);
                table.ForeignKey(
                    name: "FK_Readings_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Readings_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Books_Isbn",
            table: "Books",
            column: "Isbn",
            unique: true,
            filter: "[Isbn] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Friendships_AddresseeId",
            table: "Friendships",
            column: "AddresseeId");

        migrationBuilder.CreateIndex(
            name: "IX_Friendships_RequesterId_AddresseeId",
            table: "Friendships",
            columns: new[] { "RequesterId", "AddresseeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Reactions_AuthorId",
            table: "Reactions",
            column: "AuthorId");

        migrationBuilder.CreateIndex(
            name: "IX_Reactions_BookId_Chapter",
            table: "Reactions",
            columns: new[] { "BookId", "Chapter" });

        migrationBuilder.CreateIndex(
            name: "IX_Readings_BookId",
            table: "Readings",
            column: "BookId");

        migrationBuilder.CreateIndex(
            name: "IX_Readings_UserId_BookId",
            table: "Readings",
            columns: new[] { "UserId", "BookId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Friendships");

        migrationBuilder.DropTable(
            name: "Reactions");

        migrationBuilder.DropTable(
            name: "Readings");

        migrationBuilder.DropTable(
            name: "Books");

        migrationBuilder.DropTable(
            name: "Users");
    }
}

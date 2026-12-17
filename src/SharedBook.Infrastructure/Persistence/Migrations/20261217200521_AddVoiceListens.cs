using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedBook.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261217200521_AddVoiceListens : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "VoiceListens",
            columns: table => new
            {
                ReactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ListenerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ListenedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VoiceListens", x => new { x.ListenerId, x.ReactionId });
                table.ForeignKey(
                    name: "FK_VoiceListens_Reactions_ReactionId",
                    column: x => x.ReactionId,
                    principalTable: "Reactions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_VoiceListens_Users_ListenerId",
                    column: x => x.ListenerId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_VoiceListens_ReactionId",
            table: "VoiceListens",
            column: "ReactionId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "VoiceListens");
    }
}

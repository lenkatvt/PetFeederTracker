using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PetFeeder.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GroupInvitations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RegisteredByUserId",
                table: "FeedingRecords",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "GroupInvitation",
                columns: table => new
                {
                    TokenHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    GroupId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GroupInvitation", x => x.TokenHash);
                    table.ForeignKey(
                        name: "FK_GroupInvitation_Groups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "Groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeedingRecords_RegisteredByUserId",
                table: "FeedingRecords",
                column: "RegisteredByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_GroupInvitation_GroupId",
                table: "GroupInvitation",
                column: "GroupId");

            migrationBuilder.AddForeignKey(
                name: "FK_FeedingRecords_UserProfiles_RegisteredByUserId",
                table: "FeedingRecords",
                column: "RegisteredByUserId",
                principalTable: "UserProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Until now, whoever registered a feeding was also the one who gave it.
            migrationBuilder.Sql("UPDATE \"FeedingRecords\" SET \"RegisteredByUserId\" = \"FedByUserId\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FeedingRecords_UserProfiles_RegisteredByUserId",
                table: "FeedingRecords");

            migrationBuilder.DropTable(
                name: "GroupInvitation");

            migrationBuilder.DropIndex(
                name: "IX_FeedingRecords_RegisteredByUserId",
                table: "FeedingRecords");

            migrationBuilder.DropColumn(
                name: "RegisteredByUserId",
                table: "FeedingRecords");
        }
    }
}

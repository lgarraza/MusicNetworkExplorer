using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MusicNetworkExplorer.ArtistService.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Artists",
                columns: table => new
                {
                    MbId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    FetchedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Artists", x => x.MbId);
                });

            migrationBuilder.CreateTable(
                name: "Bands",
                columns: table => new
                {
                    MbId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Founded = table.Column<DateOnly>(type: "date", nullable: true),
                    Dissolved = table.Column<DateOnly>(type: "date", nullable: true),
                    FetchedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bands", x => x.MbId);
                });

            migrationBuilder.CreateTable(
                name: "Memberships",
                columns: table => new
                {
                    ArtistMbId = table.Column<string>(type: "text", nullable: false),
                    BandMbId = table.Column<string>(type: "text", nullable: false),
                    JoinDate = table.Column<DateOnly>(type: "date", nullable: true),
                    LeaveDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Memberships", x => new { x.ArtistMbId, x.BandMbId });
                    table.ForeignKey(
                        name: "FK_Memberships_Artists_ArtistMbId",
                        column: x => x.ArtistMbId,
                        principalTable: "Artists",
                        principalColumn: "MbId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Memberships_Bands_BandMbId",
                        column: x => x.BandMbId,
                        principalTable: "Bands",
                        principalColumn: "MbId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Artists_Name",
                table: "Artists",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Memberships_BandMbId",
                table: "Memberships",
                column: "BandMbId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Memberships");

            migrationBuilder.DropTable(
                name: "Artists");

            migrationBuilder.DropTable(
                name: "Bands");
        }
    }
}

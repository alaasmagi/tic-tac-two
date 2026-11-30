using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Configurations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    BoardWidth = table.Column<int>(type: "integer", nullable: false),
                    BoardHeight = table.Column<int>(type: "integer", nullable: false),
                    GridSizeAndWinCondition = table.Column<int>(type: "integer", nullable: false),
                    GridStartPosX = table.Column<int>(type: "integer", nullable: false),
                    GridStartPosY = table.Column<int>(type: "integer", nullable: false),
                    GamePiecesPerPlayer = table.Column<int>(type: "integer", nullable: false),
                    RelocatePiecesAfterMoves = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Configurations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Configurations_AppUsers_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "AppUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ConfigurationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerXUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlayerOUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlayerXDifficulty = table.Column<int>(type: "integer", nullable: true),
                    PlayerODifficulty = table.Column<int>(type: "integer", nullable: true),
                    State = table.Column<string>(type: "jsonb", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Games", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Games_AppUsers_PlayerOUserId",
                        column: x => x.PlayerOUserId,
                        principalTable: "AppUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Games_AppUsers_PlayerXUserId",
                        column: x => x.PlayerXUserId,
                        principalTable: "AppUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Games_Configurations_ConfigurationId",
                        column: x => x.ConfigurationId,
                        principalTable: "Configurations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Configurations",
                columns: new[] { "Id", "BoardHeight", "BoardWidth", "GamePiecesPerPlayer", "GridSizeAndWinCondition", "GridStartPosX", "GridStartPosY", "Name", "OwnerUserId", "RelocatePiecesAfterMoves" },
                values: new object[] { new Guid("5b0f3c1e-6a43-4d55-9a3e-2f7c0d1e9a01"), 5, 5, 4, 3, 0, 0, "Classical", null, 4 });

            migrationBuilder.CreateIndex(
                name: "IX_Configurations_OwnerUserId",
                table: "Configurations",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Games_ConfigurationId",
                table: "Games",
                column: "ConfigurationId");

            migrationBuilder.CreateIndex(
                name: "IX_Games_PlayerOUserId",
                table: "Games",
                column: "PlayerOUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Games_PlayerXUserId",
                table: "Games",
                column: "PlayerXUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Games_Status",
                table: "Games",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Games");

            migrationBuilder.DropTable(
                name: "Configurations");

            migrationBuilder.DropTable(
                name: "AppUsers");
        }
    }
}

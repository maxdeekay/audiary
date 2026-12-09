using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.src.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDeezerColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "MusicBrainzId",
                table: "Albums",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "DeezerCoverUrl",
                table: "Albums",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeezerId",
                table: "Albums",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Albums_DeezerId",
                table: "Albums",
                column: "DeezerId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Albums_DeezerId",
                table: "Albums");

            migrationBuilder.DropColumn(
                name: "DeezerCoverUrl",
                table: "Albums");

            migrationBuilder.DropColumn(
                name: "DeezerId",
                table: "Albums");

            migrationBuilder.AlterColumn<string>(
                name: "MusicBrainzId",
                table: "Albums",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.src.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveMusicBrainz : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Albums linked to Deezer by the backfill still point CoverUrl at Cover Art Archive.
            // Move their Deezer cover into CoverUrl before the column is dropped.
            migrationBuilder.Sql(
                "UPDATE \"Albums\" SET \"CoverUrl\" = \"DeezerCoverUrl\" WHERE \"DeezerCoverUrl\" IS NOT NULL;");

            migrationBuilder.DropIndex(
                name: "IX_Albums_MusicBrainzId",
                table: "Albums");

            migrationBuilder.DropColumn(
                name: "DeezerCoverUrl",
                table: "Albums");

            migrationBuilder.DropColumn(
                name: "MusicBrainzId",
                table: "Albums");

            migrationBuilder.DropColumn(
                name: "MusicBrainzReleaseId",
                table: "Albums");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeezerCoverUrl",
                table: "Albums",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MusicBrainzId",
                table: "Albums",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MusicBrainzReleaseId",
                table: "Albums",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Albums_MusicBrainzId",
                table: "Albums",
                column: "MusicBrainzId",
                unique: true);
        }
    }
}

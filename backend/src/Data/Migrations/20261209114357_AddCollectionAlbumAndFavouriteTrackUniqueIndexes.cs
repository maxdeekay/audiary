using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.src.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCollectionAlbumAndFavouriteTrackUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Remove duplicates so the unique indexes can be created.
            migrationBuilder.Sql("""
                DELETE FROM "FavouriteTracks" a
                USING "FavouriteTracks" b
                WHERE a."CollectionAlbumId" = b."CollectionAlbumId"
                  AND a."TrackId" = b."TrackId"
                  AND a."Id" > b."Id";
                """);

            // For duplicate albums in a collection, keep the copy the user has put the most into:
            // a rating, then a comment, then the most favourite tracks, then the oldest.
            // Favourites and activity events of the removed copies cascade.
            migrationBuilder.Sql("""
                DELETE FROM "CollectionAlbums"
                WHERE "Id" IN (
                    SELECT "Id" FROM (
                        SELECT ca."Id",
                               ROW_NUMBER() OVER (
                                   PARTITION BY ca."CollectionId", ca."AlbumId"
                                   ORDER BY (ca."Rating" IS NOT NULL) DESC,
                                            (COALESCE(ca."Comment", '') <> '') DESC,
                                            (SELECT COUNT(*) FROM "FavouriteTracks" ft
                                             WHERE ft."CollectionAlbumId" = ca."Id") DESC,
                                            ca."Id"
                               ) AS rn
                        FROM "CollectionAlbums" ca
                    ) ranked
                    WHERE rn > 1
                );
                """);

            migrationBuilder.DropIndex(
                name: "IX_FavouriteTracks_CollectionAlbumId",
                table: "FavouriteTracks");

            migrationBuilder.DropIndex(
                name: "IX_CollectionAlbums_CollectionId",
                table: "CollectionAlbums");

            migrationBuilder.CreateIndex(
                name: "IX_FavouriteTracks_CollectionAlbumId_TrackId",
                table: "FavouriteTracks",
                columns: new[] { "CollectionAlbumId", "TrackId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CollectionAlbums_CollectionId_AlbumId",
                table: "CollectionAlbums",
                columns: new[] { "CollectionId", "AlbumId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FavouriteTracks_CollectionAlbumId_TrackId",
                table: "FavouriteTracks");

            migrationBuilder.DropIndex(
                name: "IX_CollectionAlbums_CollectionId_AlbumId",
                table: "CollectionAlbums");

            migrationBuilder.CreateIndex(
                name: "IX_FavouriteTracks_CollectionAlbumId",
                table: "FavouriteTracks",
                column: "CollectionAlbumId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectionAlbums_CollectionId",
                table: "CollectionAlbums",
                column: "CollectionId");
        }
    }
}

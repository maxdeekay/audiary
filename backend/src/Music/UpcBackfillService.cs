using Microsoft.EntityFrameworkCore;
using Data;

namespace Music;

/// <summary>
/// Fills in Album.Upc for albums that have a Deezer id but no UPC yet (albums added
/// before the column existed). New albums get their UPC when they are added, so after
/// the first run this only re-checks the few albums Deezer has no UPC for.
/// </summary>
public class UpcBackfillService(IServiceProvider services, ILogger<UpcBackfillService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var deezer = scope.ServiceProvider.GetRequiredService<IDeezerService>();

            var albums = await db.Albums
                .Where(a => a.DeezerId != null && a.Upc == null)
                .OrderBy(a => a.Id)
                .ToListAsync(stoppingToken);

            if (albums.Count == 0) return;

            var filled = 0;
            foreach (var album in albums)
            {
                try
                {
                    var details = await deezer.GetAlbum(album.DeezerId!);
                    if (details?.Upc is not null)
                    {
                        album.Upc = details.Upc;
                        await db.SaveChangesAsync(stoppingToken);
                        filled++;
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning("UPC backfill: album #{AlbumId} failed: {Message}", album.Id, ex.Message);
                }

                // Stay well below Deezer's ~50 requests / 5 s limit.
                await Task.Delay(250, stoppingToken);
            }

            logger.LogInformation("UPC backfill done: {Filled} of {Total} albums updated.", filled, albums.Count);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down; the rest is picked up on the next start.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "UPC backfill failed");
        }
    }
}

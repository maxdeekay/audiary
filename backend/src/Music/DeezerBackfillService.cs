using Microsoft.Extensions.Options;
using Data;

namespace Music;

/// <summary>
/// Runs the Deezer backfill in the background on startup while Deezer is the
/// active provider. Only exact matches are saved; everything else is logged and
/// keeps working through its MusicBrainz data.
/// </summary>
public class DeezerBackfillService(
    IServiceProvider services,
    IOptions<MusicOptions> musicOptions,
    ILogger<DeezerBackfillService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!musicOptions.Value.UseDeezer) return;

        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var deezer = scope.ServiceProvider.GetRequiredService<IDeezerService>();

            await DeezerBackfill.Backfill(
                db, deezer, DeezerBackfill.Mode.ExactOnly,
                message => logger.LogInformation("{Message}", message),
                stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down; the remaining albums are picked up on the next start.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Deezer backfill failed");
        }
    }
}

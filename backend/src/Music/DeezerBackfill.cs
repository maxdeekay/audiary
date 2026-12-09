using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Albums;
using Data;

namespace Music;

/// <summary>
/// Links albums saved through MusicBrainz to their Deezer equivalent. It only
/// writes Album.DeezerId and Album.DeezerCoverUrl, so the original MusicBrainz
/// data stays intact. Only albums without a DeezerId are processed, so it is
/// safe to run repeatedly.
///
/// Runs automatically at startup (exact matches only) via DeezerBackfillService.
/// It can also be run by hand, e.g. locally:
///   dotnet run -- backfill-deezer            dry run: print matches, write nothing
///   dotnet run -- backfill-deezer --apply    save exact and loose matches
///   dotnet run -- backfill-deezer --reset    undo: clear Deezer data on legacy albums
/// </summary>
public static partial class DeezerBackfill
{
    public const string Command = "backfill-deezer";

    public enum Mode { DryRun, ExactOnly, ExactAndLoose }

    private record Match(DeezerAlbumCandidate Album, string Quality);

    /// <summary>Entry point for the command-line usage.</summary>
    public static async Task Run(IServiceProvider services, string[] args)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var deezer = scope.ServiceProvider.GetRequiredService<IDeezerService>();

        if (args.Contains("--reset"))
        {
            await Reset(db);
            return;
        }

        var mode = args.Contains("--apply") ? Mode.ExactAndLoose : Mode.DryRun;
        await Backfill(db, deezer, mode, Console.WriteLine, CancellationToken.None);
    }

    public static async Task Backfill(
        AppDbContext db, IDeezerService deezer, Mode mode, Action<string> log, CancellationToken ct)
    {
        var albums = await db.Albums
            .Where(a => a.DeezerId == null)
            .Include(a => a.Tracks)
            .OrderBy(a => a.Id)
            .ToListAsync(ct);

        if (albums.Count == 0)
        {
            log("Deezer backfill: all albums already have a Deezer id.");
            return;
        }

        log($"Deezer backfill ({mode}): checking {albums.Count} albums.");

        // Deezer ids already in use, to avoid violating the unique index.
        var claimed = await db.Albums
            .Where(a => a.DeezerId != null)
            .ToDictionaryAsync(a => a.DeezerId!, a => a.Id, ct);

        int saved = 0, skipped = 0, unmatched = 0, conflicts = 0;

        foreach (var album in albums)
        {
            var label = $"#{album.Id} {album.Artist} – {album.Title}";
            Match? match;
            try
            {
                match = await FindMatch(deezer, album);
            }
            catch (Exception ex)
            {
                log($"[error] {label}: {ex.Message}");
                unmatched++;
                continue;
            }

            if (match is null)
            {
                log($"[none] {label}");
                unmatched++;
            }
            else if (claimed.TryGetValue(match.Album.Id, out var otherId))
            {
                log($"[conflict] {label} → deezer {match.Album.Id} already used by album #{otherId}");
                conflicts++;
            }
            else
            {
                var apply = mode == Mode.ExactAndLoose || (mode == Mode.ExactOnly && match.Quality == "exact");
                log($"[{match.Quality}{(apply ? "" : ", not saved")}] {label} → deezer {match.Album.Id} " +
                    $"\"{match.Album.Title}\" ({match.Album.Artist}, {match.Album.TrackCount} tracks)");

                if (!apply)
                {
                    skipped++;
                }
                else
                {
                    album.DeezerId = match.Album.Id;
                    album.DeezerCoverUrl = match.Album.CoverUrl;
                    try
                    {
                        await db.SaveChangesAsync(ct);
                        claimed[match.Album.Id] = album.Id;
                        saved++;
                    }
                    catch (DbUpdateException)
                    {
                        // Someone added the same Deezer album through the app in the meantime.
                        await db.Entry(album).ReloadAsync(ct);
                        log($"[conflict] {label} → deezer {match.Album.Id} was claimed concurrently");
                        conflicts++;
                    }
                }
            }

            // Stay well below Deezer's ~50 requests / 5 s limit.
            await Task.Delay(250, ct);
        }

        log($"Deezer backfill done: {saved} saved, {skipped} not saved, {unmatched} unmatched, {conflicts} conflicts.");
    }

    private static async Task Reset(AppDbContext db)
    {
        // Only legacy albums (those with a MusicBrainz id) are reset; albums added through Deezer keep their id.
        var count = await db.Albums
            .Where(a => a.MusicBrainzId != null && a.DeezerId != null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.DeezerId, (string?)null)
                .SetProperty(a => a.DeezerCoverUrl, (string?)null));

        Console.WriteLine($"Cleared Deezer data on {count} legacy albums.");
    }

    private static async Task<Match?> FindMatch(IDeezerService deezer, Album album)
    {
        var artist = Normalize(album.Artist);
        var title = NormalizeTitle(album.Title);
        var localTrackCount = album.Tracks?.Count ?? 0;

        string[] queries =
        [
            $"artist:\"{album.Artist.Replace("\"", "")}\" album:\"{album.Title.Replace("\"", "")}\"",
            $"{album.Artist} {album.Title}",
        ];

        Match? looseMatch = null;

        foreach (var query in queries)
        {
            var candidates = (await deezer.SearchAlbums(query, 25))
                .Where(c => ArtistMatches(Normalize(c.Artist), artist))
                .ToList();

            var exact = candidates.Where(c => NormalizeTitle(c.Title) == title).ToList();
            if (exact.Count > 0)
                return new Match(Pick(exact, localTrackCount), "exact");

            var partial = candidates.Where(c =>
            {
                var t = NormalizeTitle(c.Title);
                return t.Length > 0 && title.Length > 0 && (t.Contains(title) || title.Contains(t));
            }).ToList();

            if (looseMatch is null && partial.Count > 0)
                looseMatch = new Match(Pick(partial, localTrackCount), "loose");
        }

        return looseMatch;
    }

    /// <summary>
    /// Prefers the edition whose track count is closest to the tracks we already
    /// stored, then proper albums over singles. Otherwise keeps Deezer's relevance order.
    /// </summary>
    private static DeezerAlbumCandidate Pick(List<DeezerAlbumCandidate> candidates, int localTrackCount) =>
        candidates
            .OrderBy(c => localTrackCount > 0 ? Math.Abs(c.TrackCount - localTrackCount) : 0)
            .ThenBy(c => c.RecordType == "album" ? 0 : 1)
            .First();

    // "Jay-Z" should match "JAY-Z & Kanye West", since MusicBrainz only gave us the first credited artist.
    private static bool ArtistMatches(string candidate, string expected) =>
        candidate == expected || (expected.Length >= 3 && candidate.StartsWith(expected));

    private static string NormalizeTitle(string title)
    {
        // Drop edition noise: "(Remastered)", "[Deluxe Edition]", " - 2011 Remaster".
        title = BracketedRegex().Replace(title, " ");
        title = EditionSuffixRegex().Replace(title, "");
        return Normalize(title);
    }

    private static string Normalize(string value)
    {
        var decomposed = value.ToLowerInvariant().Replace("&", " and ").Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(ch) || ch == ' ') sb.Append(ch);
        }

        var result = WhitespaceRegex().Replace(sb.ToString(), " ").Trim();
        if (result.StartsWith("the ")) result = result[4..];
        return result.Replace(" ", "");
    }

    [GeneratedRegex(@"[\(\[][^\)\]]*[\)\]]")]
    private static partial Regex BracketedRegex();

    [GeneratedRegex(@"\s+-\s+.*(remaster|edition|version|deluxe|anniversary|expanded|mono|stereo|live).*$", RegexOptions.IgnoreCase)]
    private static partial Regex EditionSuffixRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}

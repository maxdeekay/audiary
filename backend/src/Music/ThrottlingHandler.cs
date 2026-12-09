using System.Net;

namespace Music;

/// <summary>
/// Keeps MusicBrainz calls to one request per second (their rate limit) and
/// retries briefly when MusicBrainz answers 503/429 because it is overloaded.
/// </summary>
public class ThrottlingHandler : DelegatingHandler
{
    private static readonly SemaphoreSlim Throttle = new(1, 1);
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(3)];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken
    )
    {
        await Throttle.WaitAsync(cancellationToken);
        try
        {
            for (var attempt = 0; ; attempt++)
            {
                var response = await base.SendAsync(request, cancellationToken);

                if (!IsBusy(response.StatusCode) || attempt >= RetryDelays.Length)
                    return response;

                response.Dispose();
                await Task.Delay(RetryDelays[attempt], cancellationToken);
            }
        }
        finally
        {
            // Must not use the request's token here: if it is cancelled, Delay throws
            // and Release() is skipped, permanently deadlocking all MusicBrainz calls.
            try
            {
                await Task.Delay(1000, CancellationToken.None);
            }
            finally
            {
                Throttle.Release();
            }
        }
    }

    private static bool IsBusy(HttpStatusCode status) =>
        status is HttpStatusCode.ServiceUnavailable or HttpStatusCode.TooManyRequests;
}

namespace Music;

public class ThrottlingHandler : DelegatingHandler
{
    private static readonly SemaphoreSlim Throttle = new(1, 1);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken
    )
    {
        await Throttle.WaitAsync(cancellationToken);
        try
        {
            return await base.SendAsync(request, cancellationToken);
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
}
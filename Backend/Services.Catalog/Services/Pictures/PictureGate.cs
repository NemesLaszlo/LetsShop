using LetsShop.Common;

namespace LetsShop.Services.Catalog.Services.Pictures;

/// <summary>
/// Lets only a few pictures be open at once on this server. An open one takes a lot of memory and a processor, and the shop has to go on
/// selling meanwhile.
/// </summary>
internal sealed class PictureGate : IDisposable
{
    public const int Open = 2;

    public const int Waiting = 6;

    private readonly SemaphoreSlim _places = new(Open);
    private int _inside;

    public TimeSpan LongestWait { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Does the work as soon as there is a place.</summary>
    /// <exception cref="CommonLibraries.AppException"><see cref="ErrorCode.PictureBusy"/>: too many are waiting, or it took too long.</exception>
    public async Task<T> RunAsync<T>(Func<T> work, CancellationToken cancelToken)
    {
        try
        {
            if (Interlocked.Increment(ref _inside) > Open + Waiting || !await _places.WaitAsync(LongestWait, cancelToken))
                throw Errors.PictureBusy();
            try
            {
                return await Task.Run(work, cancelToken);
            }
            finally
            {
                _places.Release();
            }
        }
        finally
        {
            Interlocked.Decrement(ref _inside);
        }
    }

    public void Dispose() => _places.Dispose();
}

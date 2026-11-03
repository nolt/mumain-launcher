namespace Launcher.Core;

/// <summary>
/// Download speed averaged over a sliding time window, so the number shown to the
/// player does not jump with every network chunk.
/// </summary>
/// <remarks>
/// Callers pass the elapsed time themselves (a <see cref="System.Diagnostics.Stopwatch"/>
/// in production, fixed values in tests). Samples closer together than
/// <see cref="MinSampleInterval"/> are skipped: progress arrives every few KB, and
/// keeping all of them would only grow the queue without changing the average.
/// Thread-safe: progress callbacks may arrive on another thread than the reader.
/// </remarks>
public sealed class TransferRateMeter
{
    /// <summary>Default averaging window: long enough to be steady, short enough to follow real changes.</summary>
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromSeconds(5);

    // Below this much data the speed is still noise (TCP ramp-up, first chunk).
    private static readonly TimeSpan MinMeasuredSpan = TimeSpan.FromSeconds(0.5);

    private static readonly TimeSpan MinSampleInterval = TimeSpan.FromMilliseconds(100);

    private readonly TimeSpan _window;
    private readonly Lock _lock = new();
    private readonly Queue<(TimeSpan Time, long Bytes)> _samples = new();
    private (TimeSpan Time, long Bytes) _last;

    /// <summary>Creates a meter averaging over <paramref name="window"/> (default 5 s).</summary>
    public TransferRateMeter(TimeSpan? window = null) => _window = window ?? DefaultWindow;

    /// <summary>
    /// Records that <paramref name="totalBytes"/> have arrived so far, at
    /// <paramref name="elapsed"/> since the transfer started.
    /// </summary>
    public void Record(TimeSpan elapsed, long totalBytes)
    {
        lock (_lock)
        {
            if (_samples.Count > 0 && elapsed - _last.Time < MinSampleInterval)
            {
                return;
            }

            _last = (elapsed, totalBytes);
            _samples.Enqueue(_last);
            while (_samples.Count > 2 && elapsed - _samples.Peek().Time > _window)
            {
                _samples.Dequeue();
            }
        }
    }

    /// <summary>Average bytes per second over the window; 0 until at least half a second was measured.</summary>
    public double BytesPerSecond
    {
        get
        {
            lock (_lock)
            {
                if (_samples.Count < 2)
                {
                    return 0;
                }

                var first = _samples.Peek();
                var span = _last.Time - first.Time;
                return span < MinMeasuredSpan ? 0 : (_last.Bytes - first.Bytes) / span.TotalSeconds;
            }
        }
    }

    /// <summary>
    /// Time left to transfer <paramref name="remainingBytes"/> at the current speed,
    /// or null while the speed is not known yet.
    /// </summary>
    public TimeSpan? EstimateRemaining(long remainingBytes)
    {
        var rate = BytesPerSecond;
        return rate > 0 ? TimeSpan.FromSeconds(Math.Max(0, remainingBytes) / rate) : null;
    }
}

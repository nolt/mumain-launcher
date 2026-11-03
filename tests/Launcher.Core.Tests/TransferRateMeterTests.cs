using Launcher.Core;
using Xunit;

namespace Launcher.Core.Tests;

/// <summary>Download speed averaging and the time-left estimate built on it.</summary>
public class TransferRateMeterTests
{
    [Fact]
    public void BytesPerSecond_IsZeroUntilHalfASecondWasMeasured()
    {
        var meter = new TransferRateMeter();
        meter.Record(Seconds(0), 0);
        meter.Record(Seconds(0.3), 3_000);

        Assert.Equal(0, meter.BytesPerSecond);
        Assert.Null(meter.EstimateRemaining(10_000));
    }

    [Fact]
    public void BytesPerSecond_AveragesOverTheMeasuredSpan()
    {
        var meter = new TransferRateMeter();
        meter.Record(Seconds(0), 0);
        meter.Record(Seconds(1), 1_000);
        meter.Record(Seconds(2), 4_000);

        Assert.Equal(2_000, meter.BytesPerSecond, precision: 6);
    }

    [Fact]
    public void BytesPerSecond_ForgetsSamplesOlderThanTheWindow()
    {
        var meter = new TransferRateMeter(TimeSpan.FromSeconds(5));
        meter.Record(Seconds(0), 0);
        meter.Record(Seconds(1), 100_000);   // fast start, falls out of the window
        meter.Record(Seconds(7), 106_000);
        meter.Record(Seconds(8), 107_000);

        // Only 7 s and 8 s remain in the window: 1000 bytes in 1 s.
        Assert.Equal(1_000, meter.BytesPerSecond, precision: 6);
    }

    [Fact]
    public void Record_IgnoresSamplesCloserThanTheMinimumInterval()
    {
        var meter = new TransferRateMeter();
        meter.Record(Seconds(0), 0);
        meter.Record(Seconds(1), 1_000);
        meter.Record(Seconds(1.05), 999_999);   // dropped: only 50 ms after the previous one

        Assert.Equal(1_000, meter.BytesPerSecond, precision: 6);
    }

    [Fact]
    public void EstimateRemaining_DividesRemainingBytesBySpeed()
    {
        var meter = new TransferRateMeter();
        meter.Record(Seconds(0), 0);
        meter.Record(Seconds(1), 1_000);

        Assert.Equal(TimeSpan.FromSeconds(30), meter.EstimateRemaining(30_000));
    }

    private static TimeSpan Seconds(double value) => TimeSpan.FromSeconds(value);
}

/// <summary>Short, rounded-up labels for the time left.</summary>
public class TimeLeftFormatterTests
{
    [Theory]
    [InlineData(0, "5 s")]
    [InlineData(1, "5 s")]
    [InlineData(41, "45 s")]
    [InlineData(57, "1 min")]
    [InlineData(61, "2 min")]
    [InlineData(59 * 60, "59 min")]
    [InlineData(60 * 60 + 1, "1 h 01 min")]
    [InlineData(2 * 3600 + 5 * 60, "2 h 05 min")]
    public void Format_RoundsUpToAShortLabel(int seconds, string expected) =>
        Assert.Equal(expected, TimeLeftFormatter.Format(TimeSpan.FromSeconds(seconds)));
}

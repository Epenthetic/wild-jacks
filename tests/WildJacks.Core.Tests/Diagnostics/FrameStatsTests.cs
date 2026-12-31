using WildJacks.Core.Diagnostics;

namespace WildJacks.Core.Tests.Diagnostics;

public class FrameStatsTests
{
    [Fact]
    public void Empty_stats_read_zero()
    {
        var stats = new FrameStats();
        Assert.Equal(0, stats.Count);
        Assert.Equal(0, stats.Slowest);
        Assert.Equal(0, stats.AverageFps);
        Assert.Equal(new FrameSample(0, 0), stats.Sample());
    }

    [Fact]
    public void Average_fps_is_frames_over_the_time_they_cover()
    {
        var stats = new FrameStats();
        for (var i = 0; i < 120; i++)
        {
            stats.Add(1 / 60.0);
        }

        Assert.Equal(60, stats.AverageFps, 6);
        Assert.Equal(120, stats.Count);
    }

    [Fact]
    public void Slowest_is_the_longest_frame_in_the_window()
    {
        var stats = new FrameStats();
        stats.Add(0.016);
        stats.Add(0.021);
        stats.Add(0.017);
        Assert.Equal(0.021, stats.Slowest, 9);
        Assert.Equal(21, stats.Sample().SlowestMs, 6);
    }

    [Fact]
    public void A_slow_frame_drops_out_once_the_window_has_moved_past_it()
    {
        var stats = new FrameStats(windowSeconds: 5);
        stats.Add(0.1); // the hitch
        for (var i = 0; i < 299; i++)
        {
            stats.Add(1 / 60.0); // just under 5 s more: the hitch is still in the window
        }

        Assert.Equal(0.1, stats.Slowest, 9);
        for (var i = 0; i < 10; i++)
        {
            stats.Add(1 / 60.0); // now the newer frames alone cover 5 s
        }

        Assert.Equal(1 / 60.0, stats.Slowest, 9);
        Assert.InRange(stats.WindowTotal, 5 - 1e-9, 5 + 1 / 60.0 + 1e-9);
    }

    [Fact]
    public void The_window_keeps_the_newest_frame_however_long_it_took()
    {
        var stats = new FrameStats(windowSeconds: 1);
        stats.Add(0.016);
        stats.Add(3); // a stall longer than the window
        Assert.Equal(1, stats.Count);
        Assert.Equal(3000, stats.Sample().SlowestMs, 6);
    }

    [Fact]
    public void A_full_buffer_rolls_over_and_drops_the_oldest_frames()
    {
        var stats = new FrameStats(windowSeconds: 100, capacity: 4);
        foreach (var frame in new[] { 0.5, 0.01, 0.02, 0.03, 0.04, 0.05 })
        {
            stats.Add(frame);
        }

        Assert.Equal(4, stats.Count);
        Assert.Equal(0.05, stats.Slowest, 9); // the 0.5 s frame was pushed out
        Assert.Equal(0.14, stats.WindowTotal, 9);
    }

    [Fact]
    public void A_sample_counts_only_the_frames_since_the_previous_sample()
    {
        var stats = new FrameStats();
        for (var i = 0; i < 30; i++)
        {
            stats.Add(1 / 60.0);
        }

        Assert.Equal(60, stats.Sample().Fps, 6);
        for (var i = 0; i < 15; i++)
        {
            stats.Add(1 / 30.0);
        }

        var second = stats.Sample();
        Assert.Equal(30, second.Fps, 6);
        Assert.Equal(1000 / 30.0, second.SlowestMs, 6); // the slowest still looks at the whole window
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Bad_frame_times_are_ignored(double frame)
    {
        var stats = new FrameStats();
        stats.Add(0.016);
        stats.Add(frame);
        Assert.Equal(1, stats.Count);
        Assert.Equal(0.016, stats.Slowest, 9);
    }

    [Fact]
    public void Clear_forgets_every_frame()
    {
        var stats = new FrameStats();
        stats.Add(0.05);
        stats.Clear();
        Assert.Equal(0, stats.Count);
        Assert.Equal(new FrameSample(0, 0), stats.Sample());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void The_window_must_be_longer_than_zero(double window) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameStats(window));

    [Fact]
    public void The_buffer_must_hold_a_frame() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameStats(capacity: 0));

    [Theory]
    [InlineData(60, 21, "60 fps · slowest 21 ms")]
    [InlineData(59.6, 16.4, "60 fps · slowest 16 ms")]
    [InlineData(0, 0, "0 fps · slowest 0 ms")]
    public void The_readout_text_rounds_to_whole_numbers(double fps, double slowestMs, string text) =>
        Assert.Equal(text, new FrameSample(fps, slowestMs).Text);
}

using Xunit;

namespace Nox.Avalonia.Timeline.Tests;

public class TimelineMathTests
{
    private static readonly TimeSpan Step = Ms(100);

    private static TimeSpan Ms(double value) => TimeSpan.FromMilliseconds(value);

    private static TimelineClip Clip(double start, double length, TimelineLimits? limits = null) =>
        new("a", "A", Ms(start), Ms(length)) { Limits = limits };

    [Fact]
    public void A_fixed_clip_does_not_move_or_resize()
    {
        var clip = Clip(500, 200);

        Assert.Equal(clip.Start, TimelineMath.Move(clip, Ms(300), [], TimeSpan.Zero, Step));
        Assert.Equal(clip.Length, TimelineMath.ResizeEnd(clip, Ms(300), [], TimeSpan.Zero, Step));
        Assert.Equal((clip.Start, clip.Length), TimelineMath.ResizeStart(clip, Ms(100), [], TimeSpan.Zero, Step));
    }

    [Fact]
    public void Moving_keeps_within_the_limits()
    {
        var clip = Clip(500, 200, new TimelineLimits(Ms(400), Ms(900), Ms(200), Ms(200)));

        Assert.Equal(Ms(900), TimelineMath.Move(clip, Ms(5000), [], TimeSpan.Zero, Step));
        Assert.Equal(Ms(400), TimelineMath.Move(clip, Ms(-5000), [], TimeSpan.Zero, Step));
    }

    [Fact]
    public void Either_edge_snaps_to_a_mark_and_without_one_the_start_takes_a_step()
    {
        var clip = Clip(0, 200, TimelineLimits.Free);
        TimeSpan[] marks = [Ms(1000)];

        Assert.Equal(Ms(1000), TimelineMath.Move(clip, Ms(970), marks, Ms(50), Step));
        Assert.Equal(Ms(800), TimelineMath.Move(clip, Ms(830), marks, Ms(50), Step));
        Assert.Equal(Ms(300), TimelineMath.Move(clip, Ms(330), marks, Ms(50), Step));
    }

    [Fact]
    public void Resizing_the_start_keeps_the_end()
    {
        var clip = Clip(500, 500, new TimelineLimits(TimeSpan.Zero, Ms(10_000), Ms(100), Ms(800)));

        Assert.Equal((Ms(200), Ms(800)), TimelineMath.ResizeStart(clip, Ms(-5000), [], TimeSpan.Zero, Step));
        Assert.Equal((Ms(900), Ms(100)), TimelineMath.ResizeStart(clip, Ms(5000), [], TimeSpan.Zero, Step));
    }

    [Fact]
    public void Footprints_that_overlap_take_different_rows()
    {
        Assert.Equal([0, 1, 0], TimelineMath.Pack([(0, 50), (20, 80), (60, 90)]));
    }

    [Theory]
    [InlineData(1500, "1.50s")]
    [InlineData(83_250, "1:23.25")]
    public void Times_are_written_in_seconds_then_minutes(double ms, string text) =>
        Assert.Equal(text, TimelineMath.Format(Ms(ms)));
}

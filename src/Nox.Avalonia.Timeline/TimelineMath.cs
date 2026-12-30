using System.Globalization;

namespace Nox.Avalonia.Timeline;

/// <summary>The arithmetic of editing a timeline, apart from anything drawn.</summary>
internal static class TimelineMath
{
    /// <summary>A time as the ruler and readout write it when the app says nothing else.</summary>
    public static string Format(TimeSpan time) =>
        time < TimeSpan.FromMinutes(1)
            ? string.Create(CultureInfo.InvariantCulture, $"{time.TotalSeconds:0.00}s")
            : string.Create(CultureInfo.InvariantCulture, $"{(int)time.TotalMinutes}:{time.Seconds:00}.{time.Milliseconds / 10:00}");

    /// <summary>Where a moved clip starts.</summary>
    public static TimeSpan Move(TimelineClip clip, TimeSpan delta, IReadOnlyList<TimeSpan> marks, TimeSpan near, TimeSpan step)
    {
        if (!clip.CanMove)
        {
            return clip.Start;
        }

        var wanted = clip.Start + delta;
        if (near > TimeSpan.Zero)
        {
            wanted = Snap(wanted, clip.Length, marks, near, step);
        }

        return Clamp(wanted, clip.Limits!.MinStart, clip.Limits.MaxStart);
    }

    /// <summary>How long a clip lasts after its end is dragged.</summary>
    public static TimeSpan ResizeEnd(TimelineClip clip, TimeSpan delta, IReadOnlyList<TimeSpan> marks, TimeSpan near, TimeSpan step)
    {
        if (!clip.CanResize)
        {
            return clip.Length;
        }

        var end = clip.End + delta;
        if (near > TimeSpan.Zero)
        {
            end = Snap(end, TimeSpan.Zero, marks, near, step);
        }

        return Clamp(end - clip.Start, clip.Limits!.MinLength, clip.Limits.MaxLength);
    }

    /// <summary>The start and length after the start is dragged; the end stays where it is.</summary>
    public static (TimeSpan Start, TimeSpan Length) ResizeStart(
        TimelineClip clip, TimeSpan delta, IReadOnlyList<TimeSpan> marks, TimeSpan near, TimeSpan step)
    {
        if (!clip.CanResize || !clip.CanMove)
        {
            return (clip.Start, clip.Length);
        }

        var wanted = clip.Start + delta;
        if (near > TimeSpan.Zero)
        {
            wanted = Snap(wanted, TimeSpan.Zero, marks, near, step);
        }

        var limits = clip.Limits!;
        var earliest = limits.MaxLength >= clip.End ? limits.MinStart : Max(limits.MinStart, clip.End - limits.MaxLength);
        var latest = Min(limits.MaxStart, clip.End - limits.MinLength);
        var start = latest < earliest ? clip.Start : Clamp(wanted, earliest, latest);
        return (start, clip.End - start);
    }

    // The start or the end sticks to the nearest mark; with none near, the start takes a whole step.
    private static TimeSpan Snap(TimeSpan start, TimeSpan length, IReadOnlyList<TimeSpan> marks, TimeSpan near, TimeSpan step)
    {
        TimeSpan? best = null;
        var distance = near;
        foreach (var mark in marks)
        {
            Consider(mark, mark - start);
            if (length > TimeSpan.Zero)
            {
                Consider(mark - length, mark - (start + length));
            }
        }

        return best ?? (step > TimeSpan.Zero
            ? TimeSpan.FromTicks((long)Math.Round(start.Ticks / (double)step.Ticks) * step.Ticks)
            : start);

        void Consider(TimeSpan candidate, TimeSpan gap)
        {
            if (gap.Duration() <= distance)
            {
                (best, distance) = (candidate, gap.Duration());
            }
        }
    }

    /// <summary>
    /// The row each footprint takes, so that none covers another. The footprints are in pixels, with room for a
    /// label beside its block.
    /// </summary>
    public static int[] Pack(IReadOnlyList<(double Left, double Right)> footprints)
    {
        var lanes = new int[footprints.Count];
        var ends = new List<double>();
        foreach (var i in Enumerable.Range(0, footprints.Count).OrderBy(i => footprints[i].Left))
        {
            var lane = ends.FindIndex(end => end <= footprints[i].Left);
            if (lane < 0)
            {
                lane = ends.Count;
                ends.Add(0);
            }

            ends[lane] = footprints[i].Right;
            lanes[i] = lane;
        }

        return lanes;
    }

    /// <summary>The distance between ruler marks: a round number at least <paramref name="least"/> long.</summary>
    public static TimeSpan MarkEvery(TimeSpan least)
    {
        ReadOnlySpan<double> seconds = [0.01, 0.02, 0.05, 0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 900, 1800, 3600];
        foreach (var candidate in seconds)
        {
            if (TimeSpan.FromSeconds(candidate) >= least)
            {
                return TimeSpan.FromSeconds(candidate);
            }
        }

        return TimeSpan.FromHours(Math.Ceiling(least.TotalHours));
    }

    public static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max) => value < min ? min : value > max ? max : value;

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;

    private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;
}

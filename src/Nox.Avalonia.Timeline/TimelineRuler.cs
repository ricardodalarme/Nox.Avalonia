using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Nox.Avalonia.Timeline;

/// <summary>The times above the lanes, and the head of the playhead. Press or drag on it to scrub.</summary>
public class TimelineRuler : Control
{
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<TimelineRuler>();

    public static readonly StyledProperty<IBrush?> MarkerBrushProperty =
        AvaloniaProperty.Register<TimelineRuler, IBrush?>(nameof(MarkerBrush));

    private TimelineView? _owner;

    static TimelineRuler() => AffectsRender<TimelineRuler>(ForegroundProperty, MarkerBrushProperty);

    public TimelineRuler()
    {
        Focusable = true;
        ClipToBounds = true;
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public IBrush? MarkerBrush
    {
        get => GetValue(MarkerBrushProperty);
        set => SetValue(MarkerBrushProperty, value);
    }

    internal TimelineView? Owner
    {
        set
        {
            _owner = value;
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        // Painted, so that the whole strip takes the pointer.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (_owner is not { PixelsPerSecond: > 0 } owner)
        {
            return;
        }

        var pps = owner.PixelsPerSecond;
        var size = this.TryFindResource("NoxFontSizeCaption", out var found) && found is double value ? value : 11;
        var typeface = new Typeface(owner.FontFamily);
        var every = TimelineMath.MarkEvery(TimeSpan.FromSeconds(72 / pps)).TotalSeconds;
        var pen = new Pen(Foreground, 1);
        for (var i = (long)(owner.Offset.X / pps / every); ; i++)
        {
            var x = Math.Floor((i * every * pps) - owner.Offset.X) + 0.5;
            if (x > Bounds.Width)
            {
                break;
            }

            var text = owner.Write(TimeSpan.FromSeconds(i * every));
            context.DrawLine(pen, new Point(x, Bounds.Height - 6), new Point(x, Bounds.Height));
            context.DrawText(
                new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, size, Foreground),
                new Point(x + 3, 2));
        }

        if (owner.ShowPlayhead)
        {
            var x = (owner.Position.TotalSeconds * pps) - owner.Offset.X;
            var head = new StreamGeometry();
            using (var path = head.Open())
            {
                path.BeginFigure(new Point(x - 5, Bounds.Height - 8), true);
                path.LineTo(new Point(x + 6, Bounds.Height - 8));
                path.LineTo(new Point(x + 0.5, Bounds.Height));
                path.EndFigure(true);
            }

            context.DrawGeometry(MarkerBrush, null, head);
        }
    }
}

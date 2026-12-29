using Avalonia.Controls;
using Avalonia.Media;

namespace Nox.Avalonia;

/// <summary>A list row with a picture, a name and a caption; its content is the trailing slot.</summary>
public partial class ThumbnailItem : ContentControl
{
    [GeneratedStyledProperty]
    public partial IImage? Thumbnail { get; set; }

    [GeneratedStyledProperty]
    public partial string? Title { get; set; }

    [GeneratedStyledProperty]
    public partial string? Caption { get; set; }
}

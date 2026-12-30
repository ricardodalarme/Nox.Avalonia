using System.Collections.Immutable;

namespace Nox.Avalonia.Graph;

/// <summary>A small fact about a box or an answer, such as "starts quest".</summary>
/// <param name="Text">What the badge says.</param>
/// <param name="Kind">Its color and glyph; <see cref="BadgeKind.Count"/> is the plain one.</param>
/// <param name="Tip">What more there is to say, shown when the pointer rests on it.</param>
public sealed record GraphTag(string Text, BadgeKind Kind = BadgeKind.Count, string? Tip = null);

/// <summary>One way out of a node.</summary>
/// <param name="Text">What the row says.</param>
/// <param name="Target">The node it leads to, or <see langword="null"/>.</param>
public sealed record GraphPort(string Text, string? Target)
{
    /// <summary>Badges at the end of the row.</summary>
    public ImmutableArray<GraphTag> Tags { get; init; } = [];

    /// <summary>What editing starts from, when the row shows more than that, such as a number.</summary>
    public string? EditText { get; init; }

    public bool Equals(GraphPort? other) =>
        other is not null && Text == other.Text && Target == other.Target && EditText == other.EditText && Tags.SequenceEqual(other.Tags);

    public override int GetHashCode() => HashCode.Combine(Text, Target, EditText, Tags.Length);
}

/// <summary>One box of a graph.</summary>
/// <param name="Id">The identity links and positions use; unique in its graph.</param>
/// <param name="Title">The heading, badges included.</param>
/// <param name="Text">The body, shown in at most three lines unless the view grows with it.</param>
/// <param name="Ports">The ways out, one row each.</param>
/// <param name="Marked">Whether the box is drawn with a dashed outline. The title must say why.</param>
/// <param name="CanAddPort">Whether the box offers to add one more way out.</param>
public sealed record GraphNode(
    string Id,
    string Title,
    string Text,
    ImmutableArray<GraphPort> Ports,
    bool Marked = false,
    bool CanAddPort = false)
{
    /// <summary>Badges under the heading.</summary>
    public ImmutableArray<GraphTag> Tags { get; init; } = [];

    /// <summary>What editing the body starts from, when it shows more than that.</summary>
    public string? EditText { get; init; }

    /// <summary>Whether two boxes look the same, so the drawn one can stay.</summary>
    public bool SameAs(GraphNode other) =>
        Id == other.Id
        && Title == other.Title
        && Text == other.Text
        && EditText == other.EditText
        && Tags.SequenceEqual(other.Tags)
        && Marked == other.Marked
        && CanAddPort == other.CanAddPort
        && Ports.SequenceEqual(other.Ports);
}

/// <summary>The sizes of the boxes, so links and layout need no measuring.</summary>
public sealed record GraphMetrics(
    double Width = 270,
    double TitleHeight = 30,
    double TextHeight = 60,
    double PortHeight = 28,
    double BottomPadding = 8,
    double ColumnGap = 90,
    double RowGap = 36,
    double TagsHeight = 24)
{
    /// <summary>The sizes of the Nox graph theme.</summary>
    public static GraphMetrics Default { get; } = new();

    /// <summary>The height of the box of a node.</summary>
    public double HeightOf(GraphNode node) =>
        BodyTop(node) + TextHeightOf(node) + ((node.Ports.Length + (node.CanAddPort ? 1 : 0)) * PortHeight) + BottomPadding;

    /// <summary>Where the link of a port starts, from the top of the box.</summary>
    public double PortOffset(GraphNode node, int port) => BodyTop(node) + TextHeightOf(node) + (port * PortHeight) + (PortHeight / 2);

    /// <summary>The height of the body of a node.</summary>
    public double TextHeightOf(GraphNode node) => MeasureText?.Invoke(node) ?? TextHeight;

    /// <summary>Set by a view whose bodies grow with their text.</summary>
    public Func<GraphNode, double>? MeasureText { get; init; }

    private double BodyTop(GraphNode node) => TitleHeight + (node.Tags.IsEmpty ? 0 : TagsHeight);
}

/// <summary>Places boxes in columns, each one step further from where the graph starts.</summary>
public static class GraphLayout
{
    /// <summary>
    /// The place of every node. Those reachable from <paramref name="roots"/> come first; the rest are put
    /// below them.
    /// </summary>
    public static Dictionary<string, Point> Arrange(
        IReadOnlyList<GraphNode> nodes,
        IEnumerable<string> roots,
        GraphMetrics? metrics = null)
    {
        var sizes = metrics ?? GraphMetrics.Default;
        var byId = nodes.ToDictionary(static node => node.Id, StringComparer.Ordinal);
        var places = new Dictionary<string, Point>(StringComparer.Ordinal);
        var bottom = Place(roots.Where(byId.ContainsKey), 0);

        // What no root reaches: each remaining island starts its own block underneath.
        var targeted = nodes
            .Where(node => !places.ContainsKey(node.Id))
            .SelectMany(static node => node.Ports.Select(port => port.Target == node.Id ? null : port.Target))
            .ToHashSet();
        foreach (var node in nodes.OrderBy(node => targeted.Contains(node.Id) ? 1 : 0))
        {
            if (!places.ContainsKey(node.Id))
            {
                bottom = Place([node.Id], bottom + sizes.RowGap);
            }
        }

        return places;

        double Place(IEnumerable<string> start, double top)
        {
            var queue = new Queue<(string Id, int Column)>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in start)
            {
                if (!places.ContainsKey(id) && seen.Add(id))
                {
                    queue.Enqueue((id, 0));
                }
            }

            var heights = new List<double>();
            var lowest = top;
            while (queue.TryDequeue(out var next))
            {
                var node = byId[next.Id];
                while (heights.Count <= next.Column)
                {
                    heights.Add(top);
                }

                places[node.Id] = new Point(next.Column * (sizes.Width + sizes.ColumnGap), heights[next.Column]);
                heights[next.Column] += sizes.HeightOf(node) + sizes.RowGap;
                lowest = Math.Max(lowest, heights[next.Column]);
                foreach (var port in node.Ports)
                {
                    if (port.Target is { } target
                        && byId.ContainsKey(target)
                        && !places.ContainsKey(target)
                        && seen.Add(target))
                    {
                        queue.Enqueue((target, next.Column + 1));
                    }
                }
            }

            return lowest;
        }
    }
}

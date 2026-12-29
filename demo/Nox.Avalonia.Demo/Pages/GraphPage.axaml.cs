using System.Collections.Immutable;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Nox.Avalonia.Graph;

namespace Nox.Avalonia.Demo.Pages;

public partial class GraphPage : UserControl
{
    private List<GraphNode> _nodes =
    [
        new("greet", "greet  · starts here", "Welcome to Briarwood, traveller.",
            [new("1. Who are you?", "who"), new("2. Any work?", "work"), new("3. [ends] Goodbye.", null)], CanAddPort: true),
        new("who", "who", "Only the innkeeper.", [new("1. I see.", "greet")], CanAddPort: true),
        new("work", "work", "Rats in the cellar again.", [new("1. I will look.", "thanks"), new("2. Not today.", "greet")]),
        new("thanks", "thanks", "You have my thanks.", []),
        new("lost", "lost  · ! never reached", "Nothing leads here.", [], Marked: true),
    ];

    private Dictionary<string, Point> _places;

    public GraphPage()
    {
        InitializeComponent();
        _places = GraphLayout.Arrange(_nodes, ["greet"]);
        Show();
        Graph.Selected = "greet";
        Graph.NodeSelected += id => Graph.Selected = id;
        Graph.NodeMoved += (id, at) => _places[id] = at;
        Graph.LinkRequested += request =>
        {
            var index = _nodes.FindIndex(node => node.Id == request.From.Node);
            var node = _nodes[index];
            var port = node.Ports[request.From.Port] with { Target = request.Target };
            _nodes = [.. _nodes];
            _nodes[index] = node with { Ports = node.Ports.SetItem(request.From.Port, port) };
            Show();
        };
        Graph.PortRequested += id =>
        {
            var index = _nodes.FindIndex(node => node.Id == id);
            var node = _nodes[index];
            _nodes = [.. _nodes];
            _nodes[index] = node with { Ports = node.Ports.Add(new GraphPort("New choice", null)) };
            Show();
        };
    }

    private void Show() => Graph.Show(_nodes, _places);

    private void OnFit(object? sender, RoutedEventArgs e) => Graph.Fit();

    private void OnTidy(object? sender, RoutedEventArgs e)
    {
        _places = GraphLayout.Arrange(_nodes, ["greet"], Graph.Metrics);
        Show();
        Graph.Home();
    }
}

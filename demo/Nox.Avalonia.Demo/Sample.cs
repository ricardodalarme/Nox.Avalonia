using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia.Media;

namespace Nox.Avalonia.Demo;

public record Entry(string Name, string Kind, IImage Icon);

public record Kind(string Name, string Group);

public record Rule(RuleKind Kind, string Slot, string Value, bool Invalid = false);

/// <summary>A group of conditions, edited by a builder inside its row.</summary>
public sealed record RuleSet() : Rule(RuleKind.Condition, "", "")
{
    public ObservableCollection<Rule> Rules { get; } =
        [new(RuleKind.Condition, "Level", "5"), new(RuleKind.Condition, "Class", "Mage")];

    public ICommand Add => new Command(_ => Rules.Add(new Rule(RuleKind.Condition, "HP", "10")));

    public ICommand Remove => new Command(rule => Rules.Remove((Rule)rule!));

    public ICommand Move => new Command(parameter =>
    {
        var move = (RuleMove)parameter!;
        var from = Rules.IndexOf((Rule)move.Rule);
        Rules.Move(from, Math.Clamp(from + move.Offset, 0, Rules.Count - 1));
    });
}

public sealed record Choice(string Group, string Name);

public record Node(string Name, IReadOnlyList<Node> Children);

public sealed class Command(Action<object?> run) : ICommand
{
    public event EventHandler? CanExecuteChanged { add { } remove { } }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => run(parameter);
}

/// <summary>The data every page shows.</summary>
public sealed class Sample : INotifyDataErrorInfo
{
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged { add { } remove { } }

    public bool HasErrors => true;

    public string StackSize => "120";

    public Item Item { get; } = new();

    public System.Collections.IEnumerable GetErrors(string? propertyName) =>
        propertyName == nameof(StackSize) ? new[] { "Stack size must be a whole number from 1 to 99." } : Array.Empty<string>();

    public string[] Views { get; } = ["List", "Graph"];

    public string[] Rarities { get; } = ["Common", "Uncommon", "Rare", "Legendary"];

    public IImage Sword { get; } = Blade("#C9D3DC");

    public IImage[] Tiles { get; } = [Blade("#C9D3DC"), Blade("#D9813F"), Blade("#63A857"), Blade("#4F8FD0"), Blade("#D9604C"), Blade("#F0C44C")];

    public Entry[] Entries { get; } =
        [new("Iron Sword", "Weapon", Blade("#C9D3DC")), new("Ember Tonic", "Consumable", Blade("#D9813F")), new("Copper Ring", "Accessory", Blade("#F0C44C"))];

    public Kind[] Kinds { get; } =
    [
        new("Items", "Content"), new("Loot tables", "Content"), new("Shops", "Content"),
        new("Heroes", "Characters"), new("NPCs", "Characters"),
        new("Skills", "Combat"), new("Effects", "Combat"),
    ];

    public Node[] Tree { get; } =
        [new("World", [new("Briarwood Village", [new("Inn", [])]), new("North Road", [])]), new("Dungeons", [new("Crypt", [])])];

    public ObservableCollection<Rule> Rules { get; } =
        [new(RuleKind.When, "Item is used", ""), new(RuleKind.Condition, "HP", "is below"), new RuleSet(), new(RuleKind.Effect, "Restore HP", "60")];

    public IReadOnlyList<Choice> Effects { get; } =
    [
        new("Vitals", "Damage"), new("Vitals", "Heal"), new("Vitals", "Drain"), new("Inventory", "Give item"),
        new("Inventory", "Take item"), new("Movement", "Warp"), new("Movement", "Dash"), new("World", "Play visual"),
    ];

    public ICommand Nothing { get; } = new Command(_ => { });

    public ICommand Remove => new Command(rule => Rules.Remove((Rule)rule!));

    public ICommand Move => new Command(parameter =>
    {
        var move = (RuleMove)parameter!;
        var from = Rules.IndexOf((Rule)move.Rule);
        Rules.Move(from, Math.Clamp(from + move.Offset, 0, Rules.Count - 1));
    });

    // The 12 × 12 sword of the design.
    private static DrawingImage Blade(string color)
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing { Brush = Brushes.Transparent, Geometry = Geometry.Parse("M0 0h12v12H0z") });
        group.Children.Add(new GeometryDrawing
        {
            Brush = Brush.Parse(color),
            Geometry = Geometry.Parse("M9 1h2v2H9z M8 2h1v2H8z M7 3h2v2H7z M6 4h2v2H6z M5 5h2v2H5z M4 6h2v2H4z"),
        });
        group.Children.Add(new GeometryDrawing
        {
            Brush = Brush.Parse("#8A6A46"),
            Geometry = Geometry.Parse("M2 5h1v2H2z M3 7h2v2H3z M5 9h2v1H5z M2 9h1v1H2z M1 10h1v1H1z"),
        });
        return new DrawingImage(group);
    }
}

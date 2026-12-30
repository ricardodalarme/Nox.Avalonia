using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Nox.Avalonia.PropertyGrid;

namespace Nox.Avalonia.Demo;

public enum Rarity
{
    Common,
    Uncommon,
    Rare,
    Legendary,
}

public enum StatKind
{
    Flat,
    Percent,
}

[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed class Bonus
{
    public string Stat { get; set; } = "Strength";

    public StatKind Type { get; set; }

    public int Value { get; set; }
}

/// <summary>What the property grid and the data grid show.</summary>
public sealed class Item
{
    [Category("General")]
    public string Name { get; set; } = "Ember Tonic";

    [Category("General")]
    public Rarity Rarity { get; set; } = Rarity.Uncommon;

    [Category("General")]
    public bool Stackable { get; set; } = true;

    [Category("Economy")]
    public int Price { get; set; } = 45;

    [Category("Economy")]
    [Range(0, 100)]
    public double Discount { get; set; } = 10;

    [Category("Effects")]
    [DisplayName("Bonuses")]
    [TableEditor(AddText = "+ Add bonus")]
    public List<Bonus> Bonuses { get; set; } =
    [
        new() { Stat = "Strength", Value = 3 },
        new() { Stat = "Attack speed", Type = StatKind.Percent, Value = 10 },
        new() { Stat = "Max HP", Value = 25 },
    ];

    [Category("Effects")]
    public BindingList<string> Tags { get; set; } = ["potion", "fire"];

    [Category("Look")]
    public global::Avalonia.Media.Color Tint { get; set; } = global::Avalonia.Media.Colors.Orange;

    [Category("Look")]
    [DisplayName("Name color")]
    [ColorEditor]
    public string NameColor { get; set; } = "#5B9DD9";

    [Category("Look")]
    [DisplayName("Set bonus")]
    public Bonus SetBonus { get; set; } = new() { Stat = "Vigor", Value = 5 };
}

namespace Nox.Avalonia.PropertyGrid;

/// <summary>
/// Edits a list of objects as a table: one column for each public writable property of the element type,
/// named by its <see cref="System.ComponentModel.DisplayNameAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class TableEditorAttribute : Attribute
{
    /// <summary>The text of the button that adds a row.</summary>
    public string AddText { get; set; } = "+";

    /// <summary>The accessible name of the button that removes a row.</summary>
    public string RemoveText { get; set; } = "Remove";
}

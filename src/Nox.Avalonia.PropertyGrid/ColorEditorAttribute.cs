namespace Nox.Avalonia.PropertyGrid;

/// <summary>
/// Edits a string property as a color, written <c>#RRGGBB</c>. Color properties need no attribute.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ColorEditorAttribute : Attribute
{
    /// <summary>Allows <c>#RRGGBBAA</c> on a string property.</summary>
    public bool Alpha { get; set; }
}

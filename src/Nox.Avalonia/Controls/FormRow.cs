using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace Nox.Avalonia;

/// <summary>A label, its field, and below it the hint or the error.</summary>
[PseudoClasses(":error")]
[TemplatePart("PART_Label", typeof(Label))]
public partial class FormRow : ContentControl
{
    [GeneratedStyledProperty]
    public partial string? Label { get; set; }

    [GeneratedStyledProperty]
    public partial string? Hint { get; set; }

    [GeneratedStyledProperty]
    public partial string? Error { get; set; }

    [GeneratedStyledProperty(DefaultValue = 96d)]
    public partial double LabelWidth { get; set; }

    private Label? _label;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _label = e.NameScope.Find<Label>("PART_Label");
        Update(null);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ContentProperty || change.Property == ErrorProperty)
        {
            Update(change.Property == ContentProperty ? change.OldValue as Control : null);
        }
    }

    private void Update(Control? previous)
    {
        var error = !string.IsNullOrEmpty(Error);
        PseudoClasses.Set(":error", error);
        if (previous is not null)
        {
            ((IPseudoClasses)previous.Classes).Set(":error", false);
        }

        // Only the border: the message is the row's own, so the field must not repeat it.
        if (Content is Control field)
        {
            ((IPseudoClasses)field.Classes).Set(":error", error);
        }

        _label?.Target = Content as IInputElement;
    }
}

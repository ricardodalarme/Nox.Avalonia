using Avalonia.Controls;
using System.Windows.Input;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace Nox.Avalonia;

/// <summary>A reference to an asset or record: thumbnail, name, choose and clear.</summary>
[PseudoClasses(":empty", ":missing", ":dragover")]
public partial class ResourcePicker : TemplatedControl
{
    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial object? Value { get; set; }

    [GeneratedStyledProperty]
    public partial IImage? Thumbnail { get; set; }

    [GeneratedStyledProperty]
    public partial string? DisplayName { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? ChooseCommand { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? ClearCommand { get; set; }

    /// <summary>Runs with the dropped <see cref="IDataTransfer"/>; dropping is off without it.</summary>
    [GeneratedStyledProperty]
    public partial ICommand? DropCommand { get; set; }

    [GeneratedStyledProperty]
    public partial string? ChooseText { get; set; }

    /// <summary>The accessible name and tooltip of the clear button.</summary>
    [GeneratedStyledProperty]
    public partial string? ClearText { get; set; }

    /// <summary>What the name says while nothing is chosen.</summary>
    [GeneratedStyledProperty]
    public partial string? PlaceholderText { get; set; }

    [GeneratedStyledProperty]
    public partial bool IsMissing { get; set; }

    public ResourcePicker()
    {
        PseudoClasses.Set(":empty", true);
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DragLeaveEvent, (_, _) => PseudoClasses.Set(":dragover", false));
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var command = e.Key switch
        {
            Key.Enter => ChooseCommand,
            Key.Delete => ClearCommand,
            _ => null,
        };
        if (!e.Handled && command?.CanExecute(null) == true)
        {
            command.Execute(null);
            e.Handled = true;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty)
        {
            PseudoClasses.Set(":empty", Value is null);
        }
        else if (change.Property == IsMissingProperty)
        {
            PseudoClasses.Set(":missing", IsMissing);
        }
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        var accepts = DropCommand?.CanExecute(e.DataTransfer) == true;
        e.DragEffects = accepts ? DragDropEffects.Link : DragDropEffects.None;
        PseudoClasses.Set(":dragover", accepts);
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        PseudoClasses.Set(":dragover", false);
        if (DropCommand?.CanExecute(e.DataTransfer) == true)
        {
            DropCommand.Execute(e.DataTransfer);
        }
    }
}

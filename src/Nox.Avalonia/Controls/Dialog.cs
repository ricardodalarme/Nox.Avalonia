using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Nox.Avalonia;

public enum DialogKind
{
    Confirm,
    Destructive,
    Error,
}

public enum DialogResult
{
    /// <summary>Closed with Esc, the close button or the cancel action.</summary>
    Secondary,
    Primary,
    /// <summary>The action at the left, such as Discard.</summary>
    Tertiary,
}

/// <summary>
/// A question that blocks work. Put it anywhere, or show it in its own window with
/// <see cref="ShowDialogAsync"/>. A button shows when its text is set.
/// </summary>
[PseudoClasses(":confirm", ":destructive", ":error", ":windowed")]
public partial class Dialog : HeaderedContentControl
{
    [GeneratedStyledProperty]
    public partial DialogKind Kind { get; set; }

    [GeneratedStyledProperty]
    public partial string? Title { get; set; }

    [GeneratedStyledProperty]
    public partial string? PrimaryText { get; set; }

    [GeneratedStyledProperty]
    public partial string? SecondaryText { get; set; }

    [GeneratedStyledProperty]
    public partial string? TertiaryText { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? PrimaryCommand { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? SecondaryCommand { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? TertiaryCommand { get; set; }

    /// <summary>The accessible name of the close button.</summary>
    [GeneratedStyledProperty]
    public partial string? CloseText { get; set; }

    private Button? _primary;
    private Button? _secondary;
    private Button? _tertiary;
    private Button? _close;

    public Dialog()
    {
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        Update();
    }

    /// <summary>Raised when one of the actions, Esc or the close button was used.</summary>
    public event EventHandler<DialogResult>? Closed;

    /// <summary>Shows the dialog in a window over <paramref name="owner"/> until it is answered.</summary>
    public async Task<DialogResult> ShowDialogAsync(Window owner)
    {
        var window = new Window
        {
            Title = Title,
            Content = this,
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        PseudoClasses.Set(":windowed", true);
        var result = DialogResult.Secondary;
        void OnClosed(object? sender, DialogResult chosen)
        {
            result = chosen;
            window.Close();
        }

        Closed += OnClosed;
        try
        {
            await window.ShowDialog(owner);
        }
        finally
        {
            Closed -= OnClosed;
            window.Content = null;
            PseudoClasses.Set(":windowed", false);
        }

        return result;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _primary = Wire(e, "PART_PrimaryButton", DialogResult.Primary);
        _secondary = Wire(e, "PART_SecondaryButton", DialogResult.Secondary);
        _tertiary = Wire(e, "PART_TertiaryButton", DialogResult.Tertiary);
        _close = Wire(e, "PART_CloseButton", DialogResult.Secondary);
        Update();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (!Classes.Contains(":windowed"))
        {
            return;
        }

        // A destructive question starts on the safe answer.
        Dispatcher.UIThread.Post(() => (Kind == DialogKind.Confirm ? _primary : _secondary)?.Focus(NavigationMethod.Tab), DispatcherPriority.Loaded);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == KindProperty)
        {
            Update();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Key == Key.Escape)
        {
            Closed?.Invoke(this, DialogResult.Secondary);
            e.Handled = true;
        }
    }

    private Button? Wire(TemplateAppliedEventArgs e, string name, DialogResult result)
    {
        var button = e.NameScope.Find<Button>(name);
        button?.AddHandler(Button.ClickEvent, (object? _, RoutedEventArgs _) => Closed?.Invoke(this, result));
        return button;
    }

    private void Update()
    {
        PseudoClasses.Set(":confirm", Kind == DialogKind.Confirm);
        PseudoClasses.Set(":destructive", Kind == DialogKind.Destructive);
        PseudoClasses.Set(":error", Kind == DialogKind.Error);
        if (_primary is not null)
        {
            _primary.Classes.Set("destructive", Kind == DialogKind.Destructive);
            // Enter must not delete by default.
            _primary.IsDefault = Kind != DialogKind.Destructive;
        }
    }
}

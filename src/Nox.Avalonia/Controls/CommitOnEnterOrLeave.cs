using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Nox.Avalonia;

/// <summary>
/// Runs a command when Enter is pressed in a text box, or the box is left. Esc puts back the text the box
/// had when it was entered or last committed with Enter. In a box that accepts Return, Enter adds a line.
/// </summary>
public static class CommitOnEnterOrLeave
{
    public static readonly AttachedProperty<ICommand?> CommandProperty =
        AvaloniaProperty.RegisterAttached<TextBox, TextBox, ICommand?>("Command");

    private static readonly AttachedProperty<string?> BeforeProperty =
        AvaloniaProperty.RegisterAttached<TextBox, TextBox, string?>("Before");

    static CommitOnEnterOrLeave()
    {
        CommandProperty.Changed.AddClassHandler<TextBox>(static (box, _) =>
        {
            box.GotFocus -= OnGotFocus;
            box.KeyDown -= OnKeyDown;
            box.LostFocus -= OnLostFocus;
            box.GotFocus += OnGotFocus;
            box.KeyDown += OnKeyDown;
            box.LostFocus += OnLostFocus;
        });
    }

    public static ICommand? GetCommand(TextBox box) => box.GetValue(CommandProperty);

    public static void SetCommand(TextBox box, ICommand? value) => box.SetValue(CommandProperty, value);

    private static void OnGotFocus(object? sender, RoutedEventArgs e)
    {
        var box = (TextBox)sender!;
        box.SetValue(BeforeProperty, box.Text ?? string.Empty);
    }

    private static void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var box = (TextBox)sender!;
        if (e.Key == Key.Enter && !box.AcceptsReturn)
        {
            Run(box);
            box.SetValue(BeforeProperty, box.Text ?? string.Empty);
            e.Handled = true;
        }
        // An unchanged box leaves Esc to whoever closes on it, such as a dialog.
        else if (e.Key == Key.Escape && box.GetValue(BeforeProperty) is { } before && before != (box.Text ?? string.Empty))
        {
            box.Text = before;
            e.Handled = true;
        }
    }

    private static void OnLostFocus(object? sender, RoutedEventArgs e) => Run((TextBox)sender!);

    private static void Run(TextBox box)
    {
        if (GetCommand(box) is { } command && command.CanExecute(null))
        {
            command.Execute(null);
        }
    }
}

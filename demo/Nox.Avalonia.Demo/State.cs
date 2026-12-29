using Avalonia;
using Avalonia.Controls;

namespace Nox.Avalonia.Demo;

/// <summary>Holds a control in pseudo-classes, so the gallery can show a state at rest.</summary>
public static class State
{
    public static readonly AttachedProperty<string?> ForceProperty =
        AvaloniaProperty.RegisterAttached<Control, Control, string?>("Force");

    static State() => ForceProperty.Changed.AddClassHandler<Control>((control, e) =>
    {
        void Apply()
        {
            foreach (var name in ((string)e.NewValue!).Split(' '))
            {
                ((IPseudoClasses)control.Classes).Add(":" + name);
            }
        }

        // After the control settles, which resets some of them.
        control.Loaded += (_, _) => Apply();
    });

    public static void SetForce(Control control, string? value) => control.SetValue(ForceProperty, value);

    public static string? GetForce(Control control) => control.GetValue(ForceProperty);
}

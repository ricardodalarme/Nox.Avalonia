using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Nox.Avalonia;

/// <summary>
/// A number with its unit, shown in another scale than it is stored in: ticks as seconds, say.
/// <see cref="NumericUpDown.Value"/>, its limits and its step stay in the stored unit; only the text is
/// converted.
/// </summary>
public partial class UnitField : NumericUpDown
{
    /// <summary>What follows the number, such as "s" or "px".</summary>
    [GeneratedStyledProperty]
    public partial string? Unit { get; set; }

    /// <summary>How many stored units make one shown unit: 30 for ticks shown as seconds.</summary>
    [GeneratedStyledProperty(DefaultValue = 1d)]
    public partial double Factor { get; set; }

    /// <summary>Whether the stored value is a whole number, to which typed text is rounded.</summary>
    [GeneratedStyledProperty]
    public partial bool IsWholeValue { get; set; }

    private readonly TextBlock _unit = new() { Classes = { "caption" } };

    public UnitField()
    {
        _unit.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center;
        _unit.Margin = new Thickness(0, 0, 8, 0);
        InnerRightContent = _unit;
        TextConverter = new Scale(this);
    }

    protected override Type StyleKeyOverride => typeof(NumericUpDown);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == UnitProperty)
        {
            _unit.Text = Unit;
        }
        else if (change.Property == FactorProperty)
        {
            // A new converter makes the base class write the text again.
            TextConverter = new Scale(this);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Enter)
        {
            Tidy();
        }
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        if (!IsKeyboardFocusWithin)
        {
            Tidy();
        }
    }

    // Rewrites what was typed as what is stored: "1.01" at 30 ticks a second reads "1". Text that is no number stays.
    private void Tidy()
    {
        if (Value is { } value && TextConverter is { } converter)
        {
            try
            {
                if (converter.Convert(Text, typeof(decimal?), null, CultureInfo.CurrentCulture) is decimal typed && typed == value)
                {
                    SetCurrentValue(TextProperty, converter.ConvertBack(value, typeof(string), null, CultureInfo.CurrentCulture) as string);
                }
            }
            catch (FormatException)
            {
            }
        }
    }

    private sealed class Scale(UnitField owner) : IValueConverter
    {
        private decimal Factor => owner.Factor > 0 ? (decimal)owner.Factor : 1;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is decimal stored ? (stored / Factor).ToString("0.###", owner.NumberFormat) : string.Empty;

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var text = (value as string)?.Trim() ?? string.Empty;
            if (owner.Unit is { Length: > 0 } unit && text.EndsWith(unit, StringComparison.CurrentCultureIgnoreCase))
            {
                text = text[..^unit.Length].TrimEnd();
            }

            if (text.Length == 0)
            {
                return null;
            }

            var stored = decimal.Parse(text, NumberStyles.Float | NumberStyles.AllowThousands, owner.NumberFormat) * Factor;
            return owner.IsWholeValue ? Math.Round(stored, MidpointRounding.AwayFromZero) : stored;
        }
    }
}

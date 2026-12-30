using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Nox.Avalonia.ColorPicker;

/// <summary>
/// A color as a swatch and a hex box. The text is <c>#RRGGBB</c>, or <c>#RRGGBBAA</c> with transparency,
/// and empty for no color. Clicking the swatch opens a picker.
/// </summary>
[TemplatePart("PART_Text", typeof(TextBox))]
[TemplatePart("PART_View", typeof(ColorView))]
[TemplatePart("PART_Swatches", typeof(ItemsControl))]
public partial class ColorField : TemplatedControl
{
    private TextBox? _box;
    private ColorView? _view;
    private bool _syncing;
    private bool _showing;

    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial Color? Color { get; set; }

    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string? Text { get; set; }

    /// <summary>Lets the color be partly transparent.</summary>
    [GeneratedStyledProperty]
    public partial bool IsAlphaEnabled { get; set; }

    /// <summary>Quick choices shown under the picker.</summary>
    [GeneratedStyledProperty]
    public partial IEnumerable<Color>? Swatches { get; set; }

    [GeneratedStyledProperty]
    public partial string? PlaceholderText { get; set; }

    /// <summary>The accessible name and tooltip of the swatch button.</summary>
    [GeneratedStyledProperty]
    public partial string? PickText { get; set; }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_box is not null)
        {
            _box.KeyDown -= OnBoxKeyDown;
            _box.LostFocus -= OnBoxLostFocus;
        }

        if (_view is not null)
        {
            _view.ColorChanged -= OnPicked;
        }

        _box = e.NameScope.Find<TextBox>("PART_Text");
        _view = e.NameScope.Find<ColorView>("PART_View");
        if (_box is not null)
        {
            _box.Text = Text;
            _box.KeyDown += OnBoxKeyDown;
            _box.LostFocus += OnBoxLostFocus;
        }

        if (_view is not null)
        {
            ShowInView();
            _view.ColorChanged += OnPicked;
        }

        e.NameScope.Find<ItemsControl>("PART_Swatches")?.AddHandler(Button.ClickEvent, OnSwatchClick);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ColorProperty && !_syncing)
        {
            _syncing = true;
            SetCurrentValue(TextProperty, Color is { } color ? Format(color) : string.Empty);
            _syncing = false;
        }
        else if (change.Property == TextProperty && !_syncing)
        {
            _syncing = true;
            SetCurrentValue(ColorProperty, TryParse(Text, out var color) ? color : null);
            _syncing = false;
        }

        if (change.Property == TextProperty && _box is not null)
        {
            _box.Text = Text;
        }
        else if (change.Property == ColorProperty)
        {
            ShowInView();
        }
    }

    private void ShowInView()
    {
        if (_view is null || _showing)
        {
            return;
        }

        _showing = true;
        _view.Color = Color ?? Colors.White;
        _showing = false;
    }

    private void OnPicked(object? sender, ColorChangedEventArgs e)
    {
        if (!_showing)
        {
            _showing = true;
            SetCurrentValue(ColorProperty, e.NewColor);
            _showing = false;
        }
    }

    private void OnSwatchClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is Button { DataContext: Color color })
        {
            SetCurrentValue(ColorProperty, IsAlphaEnabled ? color : new Color(255, color.R, color.G, color.B));
        }
    }

    private void OnBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Commit();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && _box!.Text != Text)
        {
            _box.Text = Text;
            e.Handled = true;
        }
    }

    private void OnBoxLostFocus(object? sender, RoutedEventArgs e) => Commit();

    // What is not a color goes back to what was there.
    private void Commit()
    {
        var typed = _box!.Text?.Trim() ?? string.Empty;
        if (typed == (Text ?? string.Empty))
        {
            return;
        }

        if (typed.Length == 0)
        {
            SetCurrentValue(ColorProperty, null);
        }
        else if (TryParse(typed, out var color))
        {
            SetCurrentValue(ColorProperty, color);
        }

        _box.Text = Text;
    }

    private string Format(Color color) =>
        IsAlphaEnabled && color.A < 255
            ? FormattableString.Invariant($"#{color.R:X2}{color.G:X2}{color.B:X2}{color.A:X2}")
            : FormattableString.Invariant($"#{color.R:X2}{color.G:X2}{color.B:X2}");

    // Color.Parse reads eight digits as #AARRGGBB; here the alpha comes last, as on the web.
    private bool TryParse(string? text, out Color color)
    {
        color = default;
        var digits = text.AsSpan().Trim().TrimStart('#');
        if ((digits.Length != 6 && !(IsAlphaEnabled && digits.Length == 8))
            || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        if (digits.Length == 6)
        {
            value = (value << 8) | 0xFF;
        }

        color = new Color((byte)value, (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8));
        return true;
    }
}

using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;

namespace Nox.Avalonia;

public enum BannerKind
{
    Info,
    Success,
    Warning,
    Error,
}

/// <summary>A message that stays in the page, with an optional action and a close button.</summary>
[PseudoClasses(":info", ":success", ":warning", ":error")]
[TemplatePart("PART_CloseButton", typeof(Button))]
public partial class Banner : ContentControl
{
    [GeneratedStyledProperty]
    public partial BannerKind Kind { get; set; }

    [GeneratedStyledProperty]
    public partial string? ActionText { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? Command { get; set; }

    [GeneratedStyledProperty]
    public partial bool CanDismiss { get; set; }

    /// <summary>The accessible name of the close button.</summary>
    [GeneratedStyledProperty]
    public partial string? DismissText { get; set; }

    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsOpen { get; set; }

    private Button? _close;

    public Banner() => Update();

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_close is not null)
        {
            _close.Click -= OnClose;
        }

        _close = e.NameScope.Find<Button>("PART_CloseButton");
        if (_close is not null)
        {
            _close.Click += OnClose;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == KindProperty)
        {
            Update();
        }
        else if (change.Property == IsOpenProperty)
        {
            IsVisible = IsOpen;
        }
    }

    private void OnClose(object? sender, RoutedEventArgs e) => SetCurrentValue(IsOpenProperty, false);

    private void Update()
    {
        PseudoClasses.Set(":info", Kind == BannerKind.Info);
        PseudoClasses.Set(":success", Kind == BannerKind.Success);
        PseudoClasses.Set(":warning", Kind == BannerKind.Warning);
        PseudoClasses.Set(":error", Kind == BannerKind.Error);
    }
}

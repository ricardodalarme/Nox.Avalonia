using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Nox.Avalonia;

public enum RuleKind
{
    When,
    Condition,
    Effect,
}

/// <summary>Asks to move a rule <paramref name="Offset"/> places.</summary>
public sealed record RuleMove(object Rule, int Offset);

/// <summary>One condition or effect: a keyword, its slots (the content) and row actions.</summary>
[PseudoClasses(":invalid", ":insert-before", ":insert-after", ":group")]
public partial class RuleRow : ContentControl
{
    [GeneratedStyledProperty]
    public partial RuleKind Kind { get; set; }

    [GeneratedStyledProperty]
    public partial bool IsInvalid { get; set; }

    /// <summary>Set by the builder from the kind.</summary>
    [GeneratedStyledProperty]
    public partial string? Keyword { get; set; }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsInvalidProperty)
        {
            PseudoClasses.Set(":invalid", IsInvalid);
        }
        else if (change.Property == KindProperty)
        {
            this.FindLogicalRuleBuilder()?.UpdateKeyword(this);
        }
    }

    private RuleBuilder? FindLogicalRuleBuilder() => ItemsControl.ItemsControlFromItemContainer(this) as RuleBuilder;

    internal void SetGroup(bool group) => PseudoClasses.Set(":group", group);

    internal void Mark(bool before, bool after)
    {
        PseudoClasses.Set(":insert-before", before);
        PseudoClasses.Set(":insert-after", after);
    }
}

/// <summary>
/// An ordered list of conditions and effects. It edits nothing itself: every change is a command. Rows are
/// dragged by their keyword; Alt+Up, Alt+Down and Delete work from any slot. A builder inside a row of
/// another makes a group, such as "any of these": it takes the labels it does not set from the outer one.
/// </summary>
[PseudoClasses(":nested")]
public partial class RuleBuilder : ItemsControl
{
    [GeneratedStyledProperty]
    public partial ICommand? AddConditionCommand { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? AddEffectCommand { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? RemoveCommand { get; set; }

    /// <summary>Runs with a <see cref="RuleMove"/>.</summary>
    [GeneratedStyledProperty]
    public partial ICommand? MoveCommand { get; set; }

    [GeneratedStyledProperty]
    public partial string? WhenText { get; set; }

    [GeneratedStyledProperty]
    public partial string? IfText { get; set; }

    [GeneratedStyledProperty]
    public partial string? ThenText { get; set; }

    [GeneratedStyledProperty]
    public partial string? AddConditionText { get; set; }

    [GeneratedStyledProperty]
    public partial string? AddEffectText { get; set; }

    [GeneratedStyledProperty]
    public partial string? RemoveText { get; set; }

    [GeneratedStyledProperty]
    public partial string? MoveUpText { get; set; }

    [GeneratedStyledProperty]
    public partial string? MoveDownText { get; set; }

    private RuleRow? _dragged;
    private int _target = -1;
    private RuleRow? _host;
    private IDisposable[] _inherited = [];

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _host = this.FindAncestorOfType<RuleRow>();
        PseudoClasses.Set(":nested", _host is not null);
        _host?.SetGroup(true);
        if (_host?.FindAncestorOfType<RuleBuilder>() is { } outer)
        {
            StyledProperty<string?>[] labels =
            [
                WhenTextProperty, IfTextProperty, ThenTextProperty, AddConditionTextProperty, AddEffectTextProperty,
                RemoveTextProperty, MoveUpTextProperty, MoveDownTextProperty,
            ];
            // Below the local value, so that what this builder sets wins.
            _inherited = [.. labels.Select(label => Bind(label, outer.GetObservable(label), BindingPriority.Template))];
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _host?.SetGroup(false);
        _host = null;
        foreach (var binding in _inherited)
        {
            binding.Dispose();
        }

        _inherited = [];
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WhenTextProperty || change.Property == IfTextProperty || change.Property == ThenTextProperty)
        {
            foreach (var row in GetRealizedContainers().OfType<RuleRow>())
            {
                UpdateKeyword(row);
            }
        }
    }

    /// <summary>Moves or removes the rule of a row.</summary>
    internal void Act(RuleRow row, string action)
    {
        var item = ItemFromContainer(row);
        if (item is null)
        {
            return;
        }

        var offset = action switch { "up" => -1, "down" => 1, _ => 0 };
        var (command, parameter) = offset == 0 ? (RemoveCommand, item) : (MoveCommand, (object)new RuleMove(item, offset));
        if (command?.CanExecute(parameter) == true)
        {
            command.Execute(parameter);
        }
    }

    internal void UpdateKeyword(RuleRow row) =>
        row.Keyword = row.Kind switch { RuleKind.When => WhenText, RuleKind.Condition => IfText, _ => ThenText };

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) =>
        NeedsContainer<RuleRow>(item, out recycleKey);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new RuleRow();

    protected override void ContainerForItemPreparedOverride(Control container, object? item, int index)
    {
        base.ContainerForItemPreparedOverride(container, item, index);
        if (container is RuleRow row)
        {
            UpdateKeyword(row);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // Keys from the rows of a group inside are that group's.
        if (e.Handled
            || (e.Source as Visual)?.FindAncestorOfType<RuleBuilder>(includeSelf: true) != this
            || (e.Source as Visual)?.FindAncestorOfType<RuleRow>(includeSelf: true) is not { } row)
        {
            return;
        }

        if (e.KeyModifiers == KeyModifiers.Alt && e.Key is Key.Up or Key.Down)
        {
            Act(row, e.Key == Key.Up ? "up" : "down");
        }
        else if (e.Key == Key.Delete && e.Source is not TextBox)
        {
            Act(row, "remove");
        }
        else
        {
            return;
        }

        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.Handled
            && e.Source is Control { Name: "PART_Grip" } grip
            && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _dragged = grip.FindAncestorOfType<RuleRow>();
            e.Pointer.Capture(this);
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragged is null)
        {
            return;
        }

        var rows = GetRealizedContainers().OfType<RuleRow>().ToList();
        var y = e.GetPosition(this).Y;
        _target = rows.Count(r => r.TranslatePoint(new Point(0, r.Bounds.Height / 2), this)?.Y < y);
        for (var i = 0; i < rows.Count; i++)
        {
            rows[i].Mark(i == _target, i == rows.Count - 1 && _target == rows.Count);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_dragged is null)
        {
            return;
        }

        foreach (var row in GetRealizedContainers().OfType<RuleRow>())
        {
            row.Mark(false, false);
        }

        var from = IndexFromContainer(_dragged);
        var offset = _target < 0 ? 0 : (_target > from ? _target - 1 : _target) - from;
        if (offset != 0 && ItemFromContainer(_dragged) is { } item && MoveCommand?.CanExecute(new RuleMove(item, offset)) == true)
        {
            MoveCommand.Execute(new RuleMove(item, offset));
        }

        _dragged = null;
        _target = -1;
        e.Pointer.Capture(null);
    }
}

/// <summary>A button of a <see cref="RuleRow"/> that moves or removes it.</summary>
public class RuleActionButton : Button
{
    public static readonly StyledProperty<string?> ActionProperty =
        AvaloniaProperty.Register<RuleActionButton, string?>(nameof(Action));

    public string? Action
    {
        get => GetValue(ActionProperty);
        set => SetValue(ActionProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(Button);

    protected override void OnClick()
    {
        base.OnClick();
        if (this.FindAncestorOfType<RuleRow>() is { } row && row.FindAncestorOfType<RuleBuilder>() is { } builder && Action is { } action)
        {
            builder.Act(row, action);
        }
    }
}

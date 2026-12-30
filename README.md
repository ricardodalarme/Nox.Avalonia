<h2 align="center">Nox Theme Avalonia</h2>

<p align="center">
    <a href="https://www.nuget.org/packages/Nox.Avalonia"><img src="https://img.shields.io/nuget/v/Nox.Avalonia?color=1f72de" alt="Nuget Core"></a>
    <img src="https://img.shields.io/badge/-%2011.0-blueviolet?color=1f72de&label=NET" alt=".NET 11">
    <img src="https://img.shields.io/badge/-12.2-blueviolet?label=Avalonia" alt="Avalonia 12">
    <img src="https://img.shields.io/github/license/ricardodalarme/Nox.Avalonia" alt="License">
</p>

<p align="center">
    A comprehensive, sleek, and modern theme for <b>Avalonia UI</b> applications!
    <br />
    Designed specifically for <b>Game Engines</b>, <b>Level & Asset Editors</b>, <b>IDEs</b>, and <b>Developer Tools</b>.
</p>

<p align="center">
    <img src="preview.png" style="width: 100%;" />
</p>

### Packages Overview

| Package Name                | Description                                        | Target Framework |
| --------------------------- | -------------------------------------------------- | ---------------- |
| `Nox.Avalonia`              | Dark and light theme, tokens, icons and controls   | `net11.0`        |
| `Nox.Avalonia.Dock`         | Theme extension for `Dock.Avalonia`                | `net11.0`        |
| `Nox.Avalonia.DataGrid`     | Theme extension for `Avalonia.Controls.DataGrid`   | `net11.0`        |
| `Nox.Avalonia.PropertyGrid` | Theme extension for `bodong.Avalonia.PropertyGrid` | `net11.0`        |
| `Nox.Avalonia.Graph`        | Node graph control                                 | `net11.0`        |
| `Nox.Avalonia.ColorPicker`  | Color field and theme for the color picker         | `net11.0`        |
| `Nox.Avalonia.Timeline`     | Track timeline control                             | `net11.0`        |

### Getting Started

Install the latest Nox.Avalonia Package from [Nuget](https://www.nuget.org/packages/Nox.Avalonia)

```bash
dotnet add package Nox.Avalonia
```

#### Basic Usage (Core Theme)

##### Register NoxTheme in your App.axaml

```xml
<Application
    x:Class="Example.App"
    xmlns="https://github.com/avaloniaui"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:nox="clr-namespace:Nox.Avalonia;assembly=Nox.Avalonia"
    RequestedThemeVariant="Dark">
    <Application.Styles>
        <nox:NoxTheme />
    </Application.Styles>
</Application>
```

---

#### Optional Theme Packages

Nox includes modular theme packages for popular Avalonia control extensions:

##### 1. Docking Theme (`Nox.Avalonia.Dock`)

```bash
dotnet add package Nox.Avalonia.Dock
```

Add `<dock:DockNoxTheme />` to `App.axaml`:

```xml
<Application ...
    xmlns:dock="clr-namespace:Nox.Avalonia.Dock;assembly=Nox.Avalonia.Dock">
    <Application.Styles>
        <nox:NoxTheme />
        <dock:DockNoxTheme />
    </Application.Styles>
</Application>
```

##### 2. DataGrid Theme (`Nox.Avalonia.DataGrid`)

```bash
dotnet add package Nox.Avalonia.DataGrid
```

Add `<dg:NoxDataGridTheme />` to `App.axaml`:

```xml
<Application ...
    xmlns:dg="clr-namespace:Nox.Avalonia.DataGrid;assembly=Nox.Avalonia.DataGrid">
    <Application.Styles>
        <nox:NoxTheme />
        <dg:NoxDataGridTheme />
    </Application.Styles>
</Application>
```

##### 3. PropertyGrid Theme (`Nox.Avalonia.PropertyGrid`)

```bash
dotnet add package Nox.Avalonia.PropertyGrid
```

Add `<pg:NoxPropertyGridTheme />` to `App.axaml`:

```xml
<Application ...
    xmlns:pg="clr-namespace:Nox.Avalonia.PropertyGrid;assembly=Nox.Avalonia.PropertyGrid">
    <Application.Styles>
        <nox:NoxTheme />
        <pg:NoxPropertyGridTheme />
    </Application.Styles>
</Application>
```

##### 4. Node graph (`Nox.Avalonia.Graph`)

```bash
dotnet add package Nox.Avalonia.Graph
```

```xml
<StyleInclude Source="avares://Nox.Avalonia.Graph/NoxGraphTheme.axaml" />
```

```csharp
var places = GraphLayout.Arrange(nodes, roots: ["start"], graph.Metrics);
graph.Show(nodes, places);
graph.NodeSelected += id => graph.Selected = id;
```

The graph edits nothing: it reports `LinkRequested`, `NodeMoved`, `PortRequested` and `TextEdited`, and
the app shows the result.

- `Tags` on a `GraphNode` or `GraphPort` are badges: `new GraphTag("Starts quest", BadgeKind.Success)`.
- `IsTextHeightAuto` grows each body with its text. Arrange with `graph.Metrics` once the view is loaded,
  so that the layout knows the heights.
- `CanEditText` edits a body or an answer on a double-click or F2: Enter commits, Shift+Enter breaks a line,
  Esc cancels. Set `EditText` when the box shows more than what is edited, such as a number.

##### 5. Color picker (`Nox.Avalonia.ColorPicker`)

```bash
dotnet add package Nox.Avalonia.ColorPicker
```

Add `<cp:NoxColorPickerTheme />` to `App.axaml`, with
`xmlns:cp="clr-namespace:Nox.Avalonia.ColorPicker;assembly=Nox.Avalonia.ColorPicker"`, then:

```xml
<nox:ColorField Text="{Binding Tint}" IsAlphaEnabled="True" Swatches="{Binding ProjectColors}" />
```

`Text` is `#RRGGBB`, or `#RRGGBBAA` with transparency, and empty for none; `Color` holds the same value
as a `Color?`. The property grid theme already includes this package: it edits `Color` properties, and
`string` properties marked `[ColorEditor]`.

##### 6. Timeline (`Nox.Avalonia.Timeline`)

```bash
dotnet add package Nox.Avalonia.Timeline
```

Add `<t:NoxTimelineTheme />` to `App.axaml`, with
`xmlns:t="clr-namespace:Nox.Avalonia.Timeline;assembly=Nox.Avalonia.Timeline"`, then dock it, for
example in the bottom of a `ModuleLayout` to make its height resizable:

```xml
<nox:TimelineView ItemsSource="{Binding Tracks}"
                  Position="{Binding Position}"
                  SelectedClip="{Binding SelectedClip}"
                  IsPlaying="{Binding IsPlaying}"
                  ChangeCommand="{Binding ChangeCommand}" />
```

- Tracks and clips are records: `TimelineTrack(Id, Name, Clips)` and `TimelineClip(Id, Label, Start, Length)`,
  with times as `TimeSpan`. `Limits` says what of a clip can change; without it the clip is fixed.
- The control changes nothing. `ChangeCommand` gets a `TimelineChange` (start, length and track), which
  is one undo step; the app then gives it the new tracks. Ids keep the selection and focus in place.
- The app keeps the time: while `IsPlaying`, it advances `Position` and honors `IsLooping`.
- `TimeFormat` writes the times; without it they are in seconds. Button wording is set by the
  `...Text` properties.

| Input                                    | Does                                        |
| ---------------------------------------- | ------------------------------------------- |
| Drag, drag an edge                       | Move, resize; Alt turns snapping off        |
| Ctrl/Cmd + wheel, Shift + wheel          | Zoom, scroll sideways                       |
| Left, Right                              | Move the clip, or scrub on the ruler        |
| Shift + Left, Right                      | Resize the end; with Ctrl/Cmd, the start    |
| Ctrl/Cmd + Left, Right                   | Previous or next clip                       |
| Up, Down (with Alt)                      | Go to (move to) another track               |
| Space, Home, End                         | Play or pause, go to the start or the end   |
| Delete, Ctrl/Cmd + D, Escape             | Delete, duplicate, cancel a drag            |

---

### Using the theme

Everything below is in the `https://github.com/ricardodalarme/Nox.Avalonia` XML namespace.

| Kind            | Names |
| --------------- | ----- |
| Controls        | `Pane`, `Toolbar`, `PageHeader`, `StatusBar`, `Badge`, `ThumbnailItem`, `GroupedList`, `FormRow`, `ResourcePicker`, `RuleBuilder`, `UnitField`, `SearchMenu`, `Dialog`, `ZoomCanvas`, `ModuleLayout`, `EmptyState`, `Banner`, `Icon`, `ColorField` (color picker package) |
| Button classes  | `primary`, `destructive`, `quiet`, `icon` |
| List classes    | `flush`, `segmented`, `assets` |
| Text classes    | `title`, `heading`, `body`, `label`, `caption`, `mono` |
| Tokens          | `NoxSurface0Brush` to `NoxSurface3Brush`, `NoxTextBrush`, `NoxTextMutedBrush`, `NoxAccentBrush`, `NoxBorderBrush`, `NoxErrorBrush`, ... (all in `Themes/Tokens.axaml`) |
| Icons           | `NoxIconSave`, `NoxIconUndo`, ... (all in `Themes/Icons.axaml`), drawn with `<nox:Icon Data="{DynamicResource NoxIconSave}" />` |

No control has built-in wording: every label is a property. Keyboard: Ctrl+Tab cycles tabs, F6 cycles the panes, toolbars, tabs and status bar.

Switch between dark and light at run time with `NoxThemeManager.Instance.SetTheme(NoxThemeMode.Light)`.

The gallery in `demo/Nox.Avalonia.Demo` shows every control in every state. `dotnet run --project demo/Nox.Avalonia.Demo -- --screenshots <folder>` renders all its pages without a display.

Three of them in short:

```xml
<!-- Stored in ticks, shown in seconds: Value, Minimum and Maximum stay in ticks. -->
<nox:UnitField Value="{Binding Ticks}" Factor="30" Unit="s" IsWholeValue="True" />

<!-- The content of an "Add" button's flyout: grouped, searchable, closes on a pick. -->
<nox:SearchMenu ItemsSource="{Binding Effects}" TextSelector="{Binding Name}" GroupSelector="{Binding Group}"
                Command="{Binding Add}" SearchHint="Search effects" />
```

A `RuleBuilder` inside a row's template makes a group, such as "any of these". It has its own items and
commands, and takes the labels it does not set from the outer one.

### Contributors

- **[Ricardo Dalarme](https://github.com/ricardodalarme)** ([@ricardodalarme](https://github.com/ricardodalarme)) - Creator and maintainer of Nox Avalonia
- **[AngryCarrot789](https://github.com/AngryCarrot789)** ([@AngryCarrot789](https://github.com/AngryCarrot789)) - Original creator of the base WPF dark theme repository

This project exists thanks to all the people who contribute.

<a href="https://github.com/ricardodalarme/Nox.Avalonia/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=ricardodalarme/Nox.Avalonia" />
</a>

Want to say thanks? 🙏🏻

- Hit the ⭐ **Star** ⭐ button on GitHub!

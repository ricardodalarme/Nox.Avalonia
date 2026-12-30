# Changelog

## 2.2.0

### Changed

- `GraphMetrics.PortOffset` takes the node, since tags and growing text move the ports.

### Added

- `Nox.Avalonia.Timeline`: a `TimelineView` with tracks and clips, zoom, scrubbing, a transport bar,
  and editing by pointer and keyboard.
- `UnitField`: a number with its unit, shown in another scale than stored.
- `SearchMenu`: a grouped, searchable list for the flyout of an "Add" button.
- `RuleBuilder` can be nested in a row to make groups of rules. An add button with no command is hidden.
- `NumericUpDown` shows `InnerLeftContent` and `InnerRightContent`.
- Graph: badges on boxes and answers (`Tags`), bodies that grow with their text (`IsTextHeightAuto`),
  and editing text on the box by double-click or F2 (`CanEditText`, `TextEdited`).

### Fixed

- The last option of a segmented list keeps its right border.

## 2.1.0

### Added

- `Nox.Avalonia.ColorPicker`: a `ColorField` (swatch, hex box, picker and quick colors) and the Nox
  look for Avalonia's `ColorPicker` and `ColorView`.
- `[ColorEditor]` edits a string property of the property grid as a color.
- `ZoomCanvas.IsGridOnTop` draws the grid over the content, and `ZoomCanvas.Actions` adds buttons to
  the option bar.
- `ModuleLayout`: resizable, collapsible side panels and a bottom dock around a workspace.
- `CommitOnEnterOrLeave`: runs a command when a text box is committed; Esc puts the text back.

### Changed

- Color properties in the property grid are edited with `ColorField`.
  `Nox.Avalonia.PropertyGrid` now depends on `Nox.Avalonia.ColorPicker`.

### Fixed

- The header of a `Pane` that does not collapse is no longer a button.
- The property grid leaves Up, Down and Esc to text boxes in popups.

## 2.0.0

A rebuild on a new design system. Nothing from 1.x is kept compatible.

### Added

- Semantic tokens for colors, sizes, spacing and type, with dark and light themes.
- Controls: `Pane`, `Toolbar`, `PageHeader`, `StatusBar`, `Badge`, `ThumbnailItem`, `GroupedList`,
  `FormRow`, `ResourcePicker`, `RuleBuilder`, `Dialog`, `ZoomCanvas`, `EmptyState`, `Banner`, `Icon`.
- `Nox.Avalonia.Graph`, a node graph control.
- `[TableEditor]` for editing lists of objects as tables in the property grid.

### Changed

- .NET 11 and Avalonia 12.2.
- Every control template is new. The per-control color keys are gone.
- Inter is the default font.

### Removed

- `WindowEx`, `GroupBox`, `DisabledButtonExtras` and the `CommandBar` theme.

### Fixed

- Windows paint their background and popups open without a template override.
- Disabled buttons, left-placed tabs, `TextBlock` styles and the focus adorner.

## 1.1.1

- Fixed `CommandBar` overflow popup template part and popup bindings.

## 1.1.0

- Added `CommandBar` control theme.
- Fixed `PropertyGrid` options button size.

## 1.0.0

- Initial release of Nox theme library for Avalonia UI.
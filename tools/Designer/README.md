# GTABridge Designer

Design host for GTABridge forms. It opens a plugin's `*.Designer.cs` with the `UiKit` controls in
the toolbox, without hiding assemblies, without choosing a `bin` folder and without the workarounds
of a generic designer.

> **Status: 0.2.6 (D1.0–D1.25).** The command line, the window, the project host, the design
> surface, the property grid, the save path, event wiring, editing, the live preview and the
> Studio/packaging integration work: the project is built, its assemblies are resolved from the
> output, the compiled form opens on a `DesignSurface` with the `UiKit` toolbox, the constructor's
> controls are editable (move, resize, snap lines, align, z-order, undo/redo and clipboard), the
> grid edits properties (`Style`, `Items`) and shows the events tab with the handlers already
> wired, **Save** writes the changes back to the `*.Designer.cs` without reformatting the rest of
> the file, double-clicking an event writes the handler method to the `*.cs` and the `+=` line to
> the designer, and **Preview** (`F5`) shows the real form outside the game, interactive (a tab
> switches, a toggle toggles, the handlers run) and with the design canvas as fallback when the
> constructor is not design-safe. Studio has a **Design** button and
> `.\pack-designer.ps1` produces the release zip. A form that is not edited is byte-for-byte the
> same after a save. **D1.9 closed the phase in game** on 2026-12-09 (see
> [Verified end to end](#verified-end-to-end)) and **D1.10** added the `UiKit` 0.2.0 controls,
> including **`UiTabControl`** with real pages that switch with a click on the strip and are edited
> in place (see [Tab pages](#tab-pages)). **UiKit 0.3.0** gives every control its own colors
> (`SurfaceColor`, `BorderColor`, `TextColor`, `MutedColor`, `AccentColor`, `OnAccentColor`,
> `TrackColor`, `KnobColor`) and adds at least three new styles per control, for 13 button
> variants, 10 cards, 9 progress bars, etc. **UiKit 0.4.0** completes the palette (`FillColor`,
> `HoverColor`, `PressedColor`, `DisabledColor`, `SelectionColor`, `GlowColor`, `ShadowColor`,
> `HighlightColor`) so every variant accepts a fill, and adds `AnimationEnabled`,
> `AnimationDuration` and `AnimationEasing` to every control. **UiKit 0.5.0** adds `UiComboBox`,
> `UiRadioGroup`, `UiAccordion` and `UiToolTip` (see [New controls in 0.5.0](#new-controls-in-050)).
> The **2026-12-10 follow-up** closed
> what the first real session with `MENUTEST` exposed: a second save no longer duplicates the
> controls added since the load, pages are added/removed/renamed from the **Control** menu and the
> **`TabPages`** dialog, and the preview keeps unnamed or repeated names apart (see
> [Save](#save) and [Preview](#preview)). **0.1.4** fixes the format of the first save on a form
> that had no controls yet: the controls are created without a blank line between each pair and
> the fields are written above the class brace, with its indentation. **0.2.0** adds **New form**:
> the window writes `<Name>.cs` and `<Name>.Designer.cs` from a class name (the Visual Studio
> template, ready to design and to compile), so a menu no longer starts with hand-written files; see
> [New form](#new-form). **0.2.1** remembers the form's size: a form resized in the canvas keeps its
> `ClientSize` after **Save** and reopens at that size (`ClientSize` is not a browsable property, so
> the save path used to skip it and the form came back at its old size). **0.2.2** adds a dedicated
> folder for private fonts (`File > Fonts folder...`) and copies the files to the project output on
> every build; see [Private fonts](#private-fonts). **UiKit 0.9.0** exposes `FontFamily`,
> `FontSize` and `FontStyle` in the **UiKit** category of every kit control (the private family
> wins over the standard `Font`) and adds `UiLabel`; the family dropdown re-scans the folder, so a
> new `.ttf` appears without restarting. **UiKit 0.9.1** fixes dropping a control on a
> `UiTabControl`: it now goes to the selected page instead of vanishing (the framework moved it with
> `SetChildIndex` on the tab control after the collection had redirected it), and the saved
> `SelectedIndex` is honored when the form is reopened. **UiKit 0.9.2** hides the non-selected pages
> with `Visible` instead of clipping them with `Region`, so a control dragged over the visible page
> cannot be reparented into a hidden one; **0.2.5** stops the snapshot from capturing `Visible` when
> the control hides it (`UiTabPage`), so the page visibility stays out of the file. **UiKit 0.9.3**
> fixes the `UiInput` caret after Backspace; **UiKit 0.9.4** makes the `UiInput` type in the game.
> **0.2.4** makes
> the toolbox use the tab
> page that is on screen: a selection left inside another page (or on a nested tab control) no
> longer makes the new control land there. **0.2.3** stops saving the colours a
> control derives from
> another one (`FillColor` from `SurfaceColor`, `TextColor` from `ForeColor`, the hover/press/
> disabled shades from the fill): they were written as explicit values, so a `Click` handler that
> changed `SurfaceColor` or `ForeColor` at runtime no longer repainted anything; see
> [Save](#save). **0.2.6** adds **Window > Transparent background**, which sets the color key a
> top-level form needs (it cannot take `Color.Transparent`) and paints the checkerboard on the
> canvas; see [Transparent background](#transparent-background). The plan and the diagnosis of
> the previous designer are in [`docs/studio.md`](../../docs/studio.md); the designability
> contract is in [Designability contract](#designability-contract).

## Why its own host

The plugins, `GTABridge.dll` and `EasyHook` are marked **x86** (`32BITREQUIRED`). A 64-bit designer
cannot load them, so the `UiKit` controls never appear in its toolbox. This host is **32-bit** on
purpose, and that is also why it runs as **DPI-unaware** like `gta-vc.exe`: the canvas has to show
the same pixels as the game.

## Requirements

- Windows 10/11.
- **.NET Framework 4.8** (already present on Windows 10/11).
- The .NET SDK only to build this tool, not to run it.
- The mod project must follow the [designability contract](#designability-contract).

## Designability contract

A form opens and saves with this designer when:

- the layout lives in `InitializeComponent` (nothing laid out in the constructor);
- the class is `partial`, has a parameterless constructor and no `Application.Run`;
- the constructor does not touch the game (`UiWindow` is safe, `Player`/`Game` are not);
- controls are `public`, with a parameterless constructor and `[ToolboxItem(true)]`;
- properties are designer-serializable (`enum`, `string`, `int`, `float`, `Color`, `string[]`);
- events are `public event EventHandler`;
- `[DefaultValue]`, `[Category]` and `[Description]` are present (clean grid);
- there is no `UiWindow` inside the form (it belongs to the plugin);
- the designer runs **DPI-unaware**, like the game, so the preview matches.

## Build and test

```powershell
dotnet build tools\Designer\GTABridge.Designer\GTABridge.Designer.csproj
dotnet test  tools\Designer\GTABridge.Designer.Tests\GTABridge.Designer.Tests.csproj
```

Both projects inherit `net48` and `x86` from the repo's `Directory.Build.props`, so the tests run on
the same runtime as the designer and the game. They are **not** part of `GTABridge.Managed.slnf`:
the SDK build does not depend on this tool.

## Run

```powershell
tools\Designer\GTABridge.Designer\bin\Debug\GTABridge.Designer.exe --project <path.csproj> --form <path.Designer.cs>

# From scratch: writes Menus\MenuForm.cs and Menus\MenuForm.Designer.cs and opens it.
tools\Designer\GTABridge.Designer\bin\Debug\GTABridge.Designer.exe --project <path.csproj> --new-form MenuForm --folder <project>\Menus
```

| Option | Meaning |
|---|---|
| `--project` | Plugin or test project to build and design against. |
| `--form` | `*.Designer.cs` to open. Requires `--project`. |
| `--new-form` | Creates `<Name>.cs` and `<Name>.Designer.cs` in the project and opens the new form. Requires `--project`. |
| `--folder` | Folder for `--new-form` (inside the project folder); the project folder by default. |
| `--configuration` | `Debug` (default) or `Release`, used by the project host. Overrides the saved setting. |
| `--help`, `-h`, `/?` | Usage text. |
| `--version` | Version. |

Without arguments the window opens without a target. `--help`, `--version` and command line errors
also show a dialog, because the tool is usually launched from Explorer or Studio and a `WinExe` has
no console to write to. Errors exit with code `2`.

## Distribution and Studio

```powershell
.\pack-designer.ps1                 # artifacts\GTABridge.Designer-<version>.zip
.\release.ps1 -Version 1.0.6        # attaches it to the SDK release
```

`pack-designer.ps1` publishes the Release build, drops the symbols, checks the PE header
(`0x014C`, x86: a 64-bit build could not load the plugin) and adds `README.md`, `LICENSE` and
`THIRD-PARTY.md`. The version comes from the designer `.csproj`, independently of the SDK one, like
Studio. **Repack after changing the designer**: the zip is a snapshot, so a copy packed before a
feature landed keeps the old behaviour even though the sources are current. The title bar shows the
version and the preview status says `interactive, handlers run` when the build is the one that
runs the form, which is how an old `0.1.0` zip (read-only preview) and the `0.1.1` that still
failed to save after deleting a container are told apart from `0.1.3`, which also has the settings
dialog.

Studio's **Design** button opens this tool on the selected project:

- it looks for `GTABridge.Designer.exe` next to Studio, in a `Designer` subfolder, on the `PATH` or
  in the repository build (`tools\Designer\...\bin\Release|Debug`); Settings > **Designer** pins an
  explicit path;
- it uses the project's only `*.Designer.cs`, or asks which one when there are several (`bin` and
  `obj` are ignored);
- it starts `GTABridge.Designer.exe --project <csproj> --form <Designer.cs> --configuration Debug`
  detached, so Studio keeps running;
- when a freshly created project has no form yet, Studio offers to create `MainForm` and starts
  Designer with `--new-form MainForm` instead;
- the executable lookup also finds a sibling `GTABridge.Designer-<version>` folder (the
  `GTABridge-Setup` layout), choosing the newest version.

Designing and building happen in the x86 designer; closing it and pressing Studio's **Build** or
**Deploy** applies the saved form. The game is not needed to design.

## Verified end to end

**D1.9, 2026-12-09.** The real `MiUI` form was opened in the designer, `titleBar.Title` was changed
to `Mi menu D1.9` and `lblHint` was moved from `(14, 282)` to `(26, 276)`. **Save** produced exactly
two changed statements (2 insertions, 2 deletions; the rest of the file byte-for-byte identical) and
removed the modified `*`. `dotnet build -t:Deploy` compiled and deployed `MiUI.net.dll`; in game
**NUM9** opened the menu with the new title and the moved hint, the **Ajustes** tab, the toggle and
the slider still worked, and NUM9 closed it again
(`gtabridge-2026-12-09_185742.log`: `UiWindow<MiForm>: open`). The sample was then restored and
redeployed with `--no-incremental` so `MiUI` stays as it was, and the old `design.ps1` that hid the
x86 assemblies from the 64-bit UiTools designer is no longer needed.

## Project host

`ProjectHost` runs `dotnet build <project> -c <configuration>` in the project folder and then
`dotnet msbuild -getProperty:TargetPath -getProperty:AssemblyName`, so it uses the path the compiler
actually produced: `bin\Debug` with flat output (the GTABridge convention), `bin\Debug\net48` with
the default layout, or whatever the project configures. A failed build becomes a
`DesignerException` with the last 20 lines of the log; there is no guessing of a `bin` folder and
no Configuration dialog.

`AssemblyResolver` then resolves the plugin's dependencies (`GTABridge.dll`, `UiKit.dll`, …) from
that same output folder while the designer is open, and stops on `Dispose`.

The assemblies are loaded from a **shadow copy** (`AssemblyShadow`), not from `bin\`: Windows keeps a
loaded assembly mapped for the life of the process, and loading `…\mimenu.net.dll` directly made the
next `dotnet build` fail with `MSB3026`/`MSB3027` ("being used by another process"). The copy lives in
`%TEMP%\gtabridge-designer-shadow\<pid>-<random>` (without `.pdb`, without `ref\`, and the folders of
processes that are gone are removed on start), so `dev.ps1` can rebuild and deploy while the designer
is open. The session keeps the copy it loaded: to design the **new** build, restart the designer
(.NET Framework cannot unload assemblies).

## The window

`GTABridge.Designer.exe --project MiUI.csproj --form MiForm.Designer.cs` builds the project and then:

- **Toolbox** — `Windows Forms` plus one category per assembly in the output that contains controls
  (`UiKit`: `UiButton`, `UiCard`, `UiList`, `UiTabControl`, `UiInput`, … — 18 controls in 0.7.0).
  Double click an item to add it to the form or to the selected container. Forms are
  not listed: you design a form, you do not drop one on another. The categories come from the
  assemblies in the **project's output**, so a project that does not reference `UiKit` shows only
  `Windows Forms` and the title says `Toolbox (WinForms only)`; add the reference
  (`<ProjectReference Include="..\UiKit\UiKit.csproj" />`), build and the kit appears.
  After changing the kit, run its `deploy.ps1` (in the `UiKit` folder: it builds the kit and
  refreshes every mod output and the game folder, checking the SHA-256 of each copy) and reopen
  the form: the designer only reads the output, so a `UiKit.dll` left in `UiKit\bin\` is not the
  one it loads.
- **Colors** — every `UiKit` control exposes `SurfaceColor`, `BorderColor`, `TextColor`,
  `MutedColor`, `AccentColor`, `OnAccentColor`, `TrackColor`, `KnobColor`, `FillColor`, `HoverColor`,
  `PressedColor`, `DisabledColor`, `SelectionColor`, `GlowColor`, `ShadowColor` and
  `HighlightColor` in the `UiKit` category (plus `DangerColor`, `SuccessColor`, `WarningColor`,
  `PlaceholderColor`, `CaretColor`, `DotColor`, `LineColor` and `LabelColor` where they make
  sense). Unset values follow `UiTheme` at paint time; setting one changes only that control, like
  `BackColor`/`ForeColor` in Windows Forms. `FillColor` is the style's own fill, so `Pill`, `Neon`
  or `Glass` can be recolored, and an explicit `BorderColor`/`TextColor` wins in every variant.
  `ForeColor` is honored for text and the designer only writes the colors the mod actually changes
  (`ShouldSerialize`). The same control can therefore have a green accent on one card and a cyan
  one on another without a second theme.
- **Motion** — every control also exposes `AnimationEnabled`, `AnimationDuration` (milliseconds;
  `0` = instant) and `AnimationEasing` (`Linear`, `EaseOut`, `EaseInOut`, `EaseOutBack`, `Bounce`).
  They drive the hover/press of buttons, the toggle knob, the progress bar, the highlighted row of
  lists/tabs/steppers and the title bar close button. The designer does not run timers while saving,
  so the defaults stay out of the `*.Designer.cs`.
- **Canvas** — the compiled form on a `DesignSurface`, with the same layout the game runs. Select,
  move, resize and snap lines work with the mouse and the keyboard; the `Format` menu aligns, sizes,
  centers, spaces and changes the z-order. A folded `UiAccordion` measures its header here too and
  pushes the controls below it (UiKit 0.7.0), so two sections can be stacked; the folded `Size` is
  saved with `ExpandedHeight` and opening the form moves nothing.
- **Properties** — the standard grid for the selection, one control or several. `Style` is an enum
  drop-down, `Items` opens the **String Collection Editor**, and the events tab lists every public
  event with the handler the compiled form already wired.
- **Control menu** — the designer verbs and modal property editors of the selected control:
  **Add page**/**Remove page** for a `UiTabControl`, **TabPages...** for its page list, and the same
  items on the canvas context menu. This host's runtime `PropertyGrid` does not paint its command
  links, so the menu is the discoverable path for them.
- **Edit** — undo/redo (`Ctrl+Z`/`Ctrl+Y`), cut/copy/paste, delete and select all. The clipboard uses
  the framework's designer serialization, so a pasted control keeps its properties and its name.
- **Status bar** — loaded type, number of controls, output folder and the 32-bit host. The title
  gains a `*` as soon as something changes.
- **Save** — writes the changes to the `*.Designer.cs` (`Ctrl+S` or the button). Closing the window
  with unsaved changes asks first.
- **Settings** — `File > Settings...` (`Ctrl+,`) keeps the build configuration, the design grid,
  the property order, the close confirmation, the preview handlers and the window layout; see
  [Settings](#settings).
- **Preview** — `F5` shows the real form outside the game; see [Preview](#preview).

If the form constructor is not design-safe (it touches `Player`, `Game` or a native address), the
canvas falls back to a plain `Form` and the reason is shown; the process does not crash.

## New form

**File > New form...** (`Ctrl+N`) or the toolbar button asks for the project, the folder and the
class name, and writes the pair Visual Studio writes:

```
<project>\Menus\MenuForm.cs
<project>\Menus\MenuForm.Designer.cs
```

```csharp
// MenuForm.cs
public partial class MenuForm : Form
{
    public MenuForm()
    {
        InitializeComponent();
    }
}
```

The designer file carries the WinForms defaults (`AutoScaleDimensions`/`AutoScaleMode`,
`ClientSize = 300×300`, `Name` and `Text` with the class name, `components`, `Dispose` and the
`InitializeComponent` block). The namespace is the project's `RootNamespace` plus the folders
between the project and the form (`Menus\Screens` → `mimenu.Menus.Screens`), the encoding is UTF-8
without BOM and the line endings are CRLF, exactly what `DesignerWriter` keeps. The fields block is
empty on purpose: the first control added from the toolbox is written by the same code that edits
an existing form, and the tests compile the pair, load it on a `DesignSurface`, add a button,
save and compile the result again.

Rules the dialog enforces (and the error says which one failed):

- the name is a C# class name: letters, digits and underscores, no leading digit, no keyword;
- neither `<Name>.cs` nor `<Name>.Designer.cs` may exist already;
- the folder must be **inside the project folder**: an SDK-style project compiles only the `.cs`
  files under its own directory, so a form written outside it would not compile and the designer
  would not find its type after the build. This is the step that a hand-made menu misses.

After creating it the designer builds the project and opens the form, so **Save**, **Preview** and
the toolbox work at once. A design session cannot swap its assembly, so if another form is already
open the files are written and the window asks for a restart before opening the new one.

## Tab pages

`UiKit.UiTabControl` is a real container: its `UiTabPage` children are pages (`Panel`, not
`UserControl`), so dropping a button inside a page and editing it is the same as inside a `Panel`.
In the designer, **clicking the strip changes page** — `UiTabControlDesigner` is a
`ParentControlDesigner` that handles `WM_LBUTTONDOWN` before the surface uses the click to select
the control. The chosen page is visible and its controls are selectable, movable and configurable in
the grid; the rest are hidden with `Visible = false` (since UiKit 0.9.2), so they do not paint, do
not receive the mouse and do not take part in a drag's drop hit test.

**0.2.4** makes the toolbox use the page that is on screen: if the selection is still a control of
another page (or a nested `UiTabControl` inside a page that is no longer visible), `AddFromToolbox`
selects the visible page before creating the control. Without that, the framework created it on the
selected designer and it landed in the hidden page: it looked like the control "went back" to the
previous tab.

Pages are managed like the Windows Forms `TabControl`:

- dropping a `UiTabControl` from the toolbox creates **two pages** (`InitializeNewComponent`), so
  the control is visible and editable immediately;
- with the **tab control** selected, **Control > Add page** / **Remove page** add or remove the
  selected page, and **TabPages...** opens a dialog that lists the pages and lets you add, remove,
  rename and reorder them (`UiTabPagesEditor` creates and destroys pages through the designer host,
  so the save path writes them like any other control);
- clicking **inside** a page selects the page itself; its tab title is the `Text` property in the
  grid (`UiTabPage` makes it browsable again, because a plain `Panel` hides it);
- an empty control paints its frame at run time instead of disappearing from the preview or the
  game.

Because the pages' `Visible` is hidden from the designer (the tab control owns it) and z-order never
changes, **Save** after walking the tabs writes only the changed `SelectedIndex` (and whatever was
actually edited). That keeps the byte-for-byte round trip and the "only the edits" contract of
[Save](#save).

## New controls in 0.5.0

| Control | Styles | What it does |
|---|---|---|
| `UiComboBox` | `Boxed`, `Underline`, `Filled`, `Pill`, `Outline` | Shows the chosen option and opens a floating list owned by the form (not a new window), above or below. Mouse, wheel, arrows, `Home`/`End`, `Enter`/`Escape`; closes on an outside click. |
| `UiRadioGroup` | `List`, `Pills`, `Segmented`, `Cards`, `Dots` | Exclusive options drawn by the kit; one selected, animated dot, `SelectedIndexChanged` and `SelectedItem`. |
| `UiAccordion` | `Card`, `Underline`, `Filled`, `Ghost`, `Accent` | Collapsible section with real children. They sit under the header and the body is clipped with a `Region` when collapsed. `Content` is the same `Controls` collection. |
| `UiToolTip` | `Bubble`, `Card`, `Accent`, `Outline`, `Dark` | Context help: `SetToolTip(control, text)` like a `ToolTip`, or `ShowFor`/`ShowAt`. Above or below, never steals a click (`HTTRANSPARENT`); a dashed sample is painted in the designer. |

`UiToggle` already covers the checkbox role with its `Check` style, so no separate `UiCheckBox` was
added. The four controls are in the `UiKit` toolbox category (18 controls in 0.7.0), in
`UiKitCatalog`, in `UiKitGallery` (`UiKitDemo.exe gallery`) and in the interactive
`UiKitDemo.exe controls` window. `UiComboBox` does not open its list in the designer: edit `Items`
and `SelectedIndex` in the grid. For `UiAccordion`, drop the children on the body; the
**Expand**/**Collapse** verbs test the fold without touching the property. For `UiToolTip`, set
`TipText` and `Target` in the grid or call `SetToolTip` from the form code.

## Properties and events

`DesignerPropertyGrid` binds the surface's `ISelectionService` to the grid and adds the design-time
`EventsTab`. The runtime `PropertyGrid` does not add that tab by itself; it only appears when the
host provides an `IEventBindingService`, so `DesignHost` registers `DesignerEventBindingService` in
the surface container.

- `Style` is an enum and uses the standard `EnumConverter` (drop-down).
- `Items` is a `string[]`, so the grid offers the **String Collection Editor** out of the box.
- The events tab lists the public events and shows the handler name that `InitializeComponent`
  already attached. The service reads both WinForms `EventHandlerList` keys (`EventClick`,
  `EVENT_SELECTEDINDEXCHANGED`, …) and the direct event field C# generates for a normal
  `public event EventHandler Foo;` (the way `UiKit` declares them).
- Editing an event name records it and writes it immediately: the handler method goes to the
  code-behind `*.cs` and the `+=` line to the `*.Designer.cs` (see [Event wiring](#event-wiring)).
- Double-clicking an event row creates a unique handler when the event has none and opens the
  code-behind at the method.

`DesignHost` subscribes to `IComponentChangeService` (`ComponentChanged`, `ComponentAdded`,
`ComponentRemoved`, `ComponentRename`) and exposes `IsModified`, `Modified` and `MarkSaved`; the
window shows `*` in the title.

## Editing

A form loaded with `DesignSurface.BeginLoad(Type)` runs its constructor, and the framework marks the
controls the constructor created as `InheritedReadOnly`: the property grid turns read-only and the
standard commands refuse to move them. That is exactly the form this host has to edit, so after the
load `DesignerInheritanceService` replaces the inheritance service with one that answers
`NotInherited`, the attribute each designer cached is cleared and the type descriptors are refreshed.
The controls are then designer-owned for the rest of the session; the save path is still the diff,
so nothing is regenerated.

With that in place:

- **Move and resize** — drag the selection or its handles; the framework draws the snap lines of the
  other controls. The keyboard works too: arrows move one pixel, `Shift`+arrows resize one pixel,
  `Ctrl`+arrows snap to the next snap line and `Ctrl+Shift`+arrows snap the size.
- **Align, size, center, spacing** — the `Format` menu uses `StandardCommands.AlignLeft`/`Right`/
  `Top`/`Bottom`/`AlignHorizontalCenters`/`AlignVerticalCenters`, `SizeToControl`/`Width`/`Height`,
  `SizeToGrid`, `CenterHorizontally`/`CenterVertically` and the `HorizSpace*`/`VertSpace*` commands.
  The designer enables them only when the selection allows it.
- **Z-order** — `Bring to Front` and `Send to Back`; the save path rewrites the `Controls.Add` lines
  in the new order (that order is the z-order).
- **Undo and redo** — `Ctrl+Z`/`Ctrl+Y` or the `Edit` menu. Property changes, moves, resizes, aligns,
  z-order and the add/remove of controls are recorded. `DesignerUndoEngine` keeps the framework units
  for properties and a small custom step for each added or removed control, with its parent and index:
  the framework's own `Controls`/`Parent` units cannot be restored for a compiled form and are
  filtered out (`DesignerChangeService`), which used to clear the whole form on undo. The z-order
  step is captured by `DesignerCommands` around `Bring to Front`/`Send to Back`.
- **Clipboard** — `Ctrl+X`/`Ctrl+C`/`Ctrl+V` and `Delete` use the framework's `CommandSet` and
  `CodeDomComponentSerializationService`. `DesignerSerializationService` is the adapter the commands
  ask for (`IDesignerSerializationService`); the runtime surface does not provide one. A pasted
  control keeps its properties and receives a unique name from `DesignerNameCreationService`.

Keyboard shortcuts are handled by the window (`ProcessCmdKey`) only while the canvas has focus, so
the property grid keeps its own undo/copy/delete for the text editors and the toolbox keeps the
arrows for its tree. The menu shows the shortcut text; it does not register the shortcut itself.

## Preview

**Preview** (`F5`, the button or `View > Preview`) shows the real form outside the game. The
designer creates a second instance of the compiled root type and embeds it in the canvas as a
borderless child (`TopLevel = false`, `FormBorderStyle = None`), centered in an auto-scroll panel:
the plugin paints its own controls without the design grid, the selection handles or the
design-time values. **Design** (the same button) restores the design surface without reloading it.

That is what the game shows: `UiWindow<TForm>` hosts the form as a borderless child over Vice City,
so the Windows caption, the minimize/maximize buttons and the window border never appear in game and
the preview does not draw them either. A menu that needs a header inside the form uses a control
(the kit's `UiTitleBar`, for example), not `FormBorderStyle`.

`DesignerPreview.Sync` copies the current designer state over the preview: the same values
`DesignerWriter` would save (`Text`, `Location`, `Size`, `Style`, `Items`, colors, font, …), the
controls added or removed in the session and their z-order. Editing a property in the grid while
the preview is visible updates it immediately, before the next build. The root `ClientSize` travels in
the snapshot like any other value (0.2.1), so the preview shows the form at the size it will have.

The design tree and the fresh instance are paired by a unique **key** that `DesignerSnapshot`
assigns to every control (its name, or `name#2`, or the type name when it has none). A constructor
control with no `Name`, or two controls with the same one, therefore keep their own preview
control; type and position are the fallback. This is what made a `UiTabControl` show both pages
with their own titles instead of collapsing them into one.

The preview is **interactive**: it is the compiled form, so a click on a `UiTabControl` switches
page, a toggle toggles, a slider drags and a button runs the handler the form wired, exactly as in
game. That is what makes it useful to try the navigation and the state changes before deploying.
Because a handler that calls the game API has no game to talk to (a native access violation closes
the designer process), `View > Run handlers in preview` turns them off: the form is then read-only,
with a `NativeWindow` per control swallowing mouse buttons, the wheel and the keyboard, which is
what a pure layout check needs. The option applies at once to the visible preview. If a handler
throws a managed exception, the window reports it and the designer keeps running; a native access
violation (a game address that is not mapped here) cannot be caught, which is why the option
exists. The status bar states `interactive, handlers run` (or `read-only, handlers off`); if that
text is missing, the running copy is older than **0.1.1** and its preview is the old read-only one.
Use **0.2.0 or newer**: `0.1.1` had the interactive preview but still failed to save after deleting
a container (`Two edits overlap`), the settings dialog arrived in `0.1.3`, `0.1.4` fixes the
format of the first save on an empty form, and `0.2.0` adds **New form**.

If the constructor is not design-safe, `DesignerPreview.Load` catches the exception, keeps it in
`Error` and returns `false`: the window shows the reason and keeps the design canvas. When the
design host itself already fell back to a plain `Form`, **Preview** is disabled.

## Save

The form is loaded as a **compiled type**, so the design surface marks the controls created by the
constructor as inherited and read-only and the framework serializer skips them. Regenerating the
file with CodeDom would also rewrite it whole. The save path therefore does two things:

1. `DesignerSnapshot` captures the live form right after loading (the baseline) and again at save.
2. `DesignerWriter` compares the two and edits only the statements that changed:
   - a property value (`Style`, `Items`, `Text`, `Location`, `Size`, `ClientSize`, `Visible`, …) is
     replaced in place, or inserted in alphabetical order when the property was not written before;
   - a renamed control renames its field, its `this.old` references and its `// name` header;
   - a control added from the toolbox gets its field, creation statement, `// name` block and
     `Controls.Add`;
   - a removed control loses the same four pieces (deleting a container also removes its
     children's fields, blocks and `Controls.Add` lines, and each line is removed once: a child's
     `Controls.Add` is also a statement of its parent, so walking both used to record it twice);
   - a z-order change rewrites the `Controls.Add` lines of the parent in the new order.

The form's own size was the one property the save path could not see: `ClientSize` is
`[Browsable(false)]` on `Control`, so the property capture skipped it and a form resized in the
canvas reopened at the old size. **0.2.1** captures it explicitly for the root (the generic pass
still skips it), and `ResizedForm_WritesTheClientSize` locks it.

Controls are paired by identity first and by name and type second, so a control that undo restored
(a new instance with the same name) is seen as the same control, not as a remove plus an add.
After a successful save the baseline is **refreshed** to the file that was just written, so a
second save in the same session does not see the controls added since the load as new again; a
writer guard also skips a field that already exists, as a second line of defence.
Design-only properties (`Locked`, `DrawGrid`, `GridSize`, `CurrentGridSize`, …) are not captured:
they belong to the designer, not to the form, and writing them would not compile.

**0.2.3** stops writing the properties a control derives from another one. The snapshot compares
values, so changing `SurfaceColor` also changes the `FillColor` getter (and `TextColor` follows
`ForeColor`, the hover/press/disabled shades follow the fill); the save used to write those copies
too, and from then on the derived property was explicit and the base one did nothing at runtime — a
`Click` handler that set `SurfaceColor` or `ForeColor` on a `UiButton` looked like it was ignored.
The writer now asks the control's own `ShouldSerializeXxx` (`PropertyDescriptor.ShouldSerializeValue`)
before writing a property that is not in the file yet, and keeps writing a statement that is already
there (so resetting a property to its default still reaches the file). `DerivedColor_...`,
`NewControl_WritesOnlyThePropertiesItSerializes` and `ResetColor_StillUpdatesAnExistingStatement`
lock the three cases. If an older save already froze the copies, delete those lines once: they are
the values the control computes by itself.

`DesignerSource` scans `InitializeComponent` (statements may span several lines, as an `Items`
array does) and the `private` fields, and `Apply` patches the original text. Nothing else is
touched: comments, regions, the XML doc comment, the encoding and the line endings stay as they
were. With no edits the writer returns the input, so **open → save → no diff**.

Values are generated with the framework's CodeDom serializers, which is why the output matches a
WinForms `.Designer.cs` (`Color.FromArgb`, `new Size(...)`, `new string[] { ... }`, enum members).
Numbers use the invariant culture: a Spanish machine writes `1.5F`, not `1,5F`.

`DesignerNameCreationService` gives a control created from the toolbox a name (`uiButton1`,
`button1`, …); the design surface loaded from a type does not provide one.

Limits (0.2.0): images, icons, cursors and other resources are not written (they need a `.resx`,
which comes later). Undoing an add removes the control from the form but keeps the instance in the
design container until the session ends, so redo can put the same instance back.

## Settings

`File > Settings...` (`Ctrl+,`) opens the preferences dialog. It edits a copy of
`DesignerSettings`, so **Cancel** leaves the running session untouched, and the accepted values are
applied at once (property order, grid, preview handlers) and written to
`%APPDATA%\GTABridge\Designer\settings.ini` for the next session:

- **Build** — `Debug` or `Release` for the next `dotnet build`. `--configuration` still wins when it
  is passed on the command line, which is what Studio and the scripts do.
- **Design grid** — show the grid, snap to it, grid size (2–64 px), snap lines and smart tags. They
  are pushed into the `WindowsFormsDesignerOptionService` of the surface, so the canvas changes
  without rebuilding the project.
- **Editor** — property order (`Categorized` or `Alphabetical`), ask before closing with unsaved
  changes, and run the form handlers in the preview by default (the same value as
  `View > Run handlers in preview`).
- **Window** — remember position, size and the widths of the toolbox and properties panels.

The file is plain `key=value`: it can be edited by hand, unknown keys are ignored and a missing or
out-of-range value falls back to the default instead of breaking the window (`GridSize` is clamped,
a rectangle that no longer touches a connected screen is not restored). Writes go to a temporary
file first, so a crash never leaves a truncated settings file. `GTABRIDGE_DESIGNER_SETTINGS`
overrides the path, which is useful for a portable copy and for the automated GUI checks.

## Event wiring

The events tab shows the handler the compiled form already attached. Choosing another name (or
double-clicking a row with no handler) writes both files at once:

1. `DesignerCodeFile` inserts the method before the closing brace of the partial class, with the
   signature of the delegate's `Invoke` and the indentation of the first member. `EventHandler`
   becomes `private void ok_Click(object sender, System.EventArgs e)`; `MouseEventHandler` uses its
   own `MouseEventArgs`; a generic delegate is expanded. An existing method with that name is left
   alone.
2. `DesignerEventWriter` adds `this.ok.Click += new System.EventHandler(this.ok_Click);` after the
   last property of the control block (the WinForms order). A form event is `this.Load += …`, not
   `this.form.Load += …`. Changing the name replaces it in place; clearing the event removes the
   line and keeps the method, as Visual Studio does.

`DesignerFile` reads and writes both files with their encoding, BOM and line endings, and does not
touch a file whose text did not change. The handler is written first, so a `+=` line never points at
a method that is not there.

The events tab uses `EventHandlerNameConverter` to offer the methods of the form whose signature
matches the event; the value is still a string, so a new name can be typed. The rows are painted by
the internal `PropertyGridView`, which is the control that receives the double click (the
`PropertyGrid` does not forward it), so `DesignerPropertyGrid` hooks both. `ShowCode` opens the
code-behind at the method with the shell association and falls back to Notepad.

If the control is not in the `.Designer.cs` yet (added from the toolbox and not saved), the binding
stays pending and `Save` writes it after the control. Wiring an event that the constructor already
attaches in hand-written code adds a second `+=`; remove the hand-written one if the designer takes
over. Those are the D1.5 limits.

## Private fonts

`UiFonts` (UiKit 0.5.0) loads `.ttf`/`.otf`/`.ttc` from a folder with a
`PrivateFontCollection`, without installing them in Windows. The designer has its own folder for
them: **`%APPDATA%\GTABridge\Designer\Fonts`** (`GTABRIDGE_DESIGNER_FONTS` overrides it).
**File > Fonts folder...** creates it, opens it in Explorer and writes a `README.txt` with the
example below.

At startup the designer adds that folder to `GTABRIDGE_FONTS` for its own process, and every build
copies the font files to `<project output>\Fonts`. The form is then loaded from a shadow copy of
that output, so `UiFonts` finds the files next to `UiKit.dll` on the canvas and in the preview; and
because the `GTABridge.VC` package deploys the whole output, `dotnet build -t:Deploy` leaves them in
`<game>\GTABridge\Fonts` too.

**Build does not deploy.** The Designer's **Build** compiles and refreshes `<project output>\Fonts`,
but the game keeps the copy in `<game>\GTABridge\Fonts` until you deploy (`dev.ps1`, or
`dotnet build -t:Deploy`). A font that appears on the canvas and in the preview but silently falls
back in the game is almost always a missing deploy, not a missing font: check that the family's
`.ttf` is in `<game>\GTABridge\Fonts` (and in the mod's `bin\<config>\Fonts`).

With **UiKit 0.9.0** the font is a property, not code: every `UiControl`/`UiPanel` shows
**FontFamily**, **FontSize** and **FontStyle** in the **UiKit** category. `FontFamily` is a
dropdown that lists the folder's families first and the installed ones after; it calls
`UiFonts.Refresh()` when it opens, so a `.ttf` copied while the designer is open appears without a
restart. The UiKit family wins over the standard `Font`, and `UiLabel` is the label control that
uses it. **Save** writes the values to the `*.Designer.cs`:

```csharp
this.uiLabel1.FontFamily = "Rage Italic";
this.uiLabel1.FontSize = 18F;
```

The form constructor can still set `UiTheme.Title = UiFonts.Create(...)` when the whole menu should
use the private font. A project can also keep its own `<project>\Fonts` and mark it to copy to the
output (`<None Include="Fonts\*.ttf" CopyToOutputDirectory="PreserveNewest" />`);
`GTABRIDGE_FONTS` points at another folder when the files live elsewhere.

The standard `Font` property of the kit controls is hidden from the grid: the Windows font editor
only lists installed fonts. The first kit update (0.9.0) needs one designer restart to load the new
`UiKit.dll`; after that, changing the font or adding a family is live.

The `PropertyGrid` font editor lists **installed** fonts, not the private collection, and
`new Font("Familia", ...)` does not see it. Set a private font in code with
`UiFonts.Create("Familia", size, style)`; the generated `*.Designer.cs` keeps the default font and
the constructor applies the private one. The `UiKitDemo` *Ajustes* page is the working example:
`Fonts\Silkscreen-Regular.ttf`, a label with the private font and the same result in the designer
and in the app. Details and the API are in `UiKit\README.md`.

## Transparent background

Windows Forms does not accept `Color.Transparent` in the `BackColor` of a top-level form
(*Control does not support transparent background colors*): a window has no parent to paint
through. The transparent background of a form is a **`TransparencyKey` equal to its
`BackColor`**, the color-keyed layered window that Windows and the game support. The property
grid offers both, and **Window > Transparent background** sets the pair for you (and clears it
again when it is checked).

While the pair matches, the canvas paints a **checkerboard** over the form background —the same
signal Visual Studio gives for a transparent control— so the canvas shows what the game will show
through. The checkerboard is design-time only: it is not saved and does not touch the form.

The key is the form's own background color, so **every control that paints that same color is part
of the background too**. With UiKit that is usually what a menu wants: the pages of a
`UiTabControl` use `UiTheme.Background`, so the whole menu background becomes transparent and the
text, buttons and cards (which paint their own `SurfaceColor`) stay. A control that must stay
opaque needs its own background color (`SurfaceColor`, `BackColor`).

To keep the game visible through the background but dimmed, instead of fully transparent, the mod
sets `UiWindow<MainForm>.BackgroundOpacity` (0..1) and `BackgroundColor`; the helper puts a
translucent, click-through window between the game and the form. Details in
[`docs/comandos-gameplay.md`](../../docs/comandos-gameplay.md) §5.17.

The pair is saved as two ordinary statements (`this.BackColor` and `this.TransparencyKey`), so the
form keeps the transparent background in Visual Studio and in the game without the designer.

## Tests

```powershell
dotnet test tools\Designer\GTABridge.Designer.Tests\GTABridge.Designer.Tests.csproj

# Includes the real-project tests: builds the project and loads its form type.
$env:GTABRIDGE_DESIGNER_PROJECT = 'C:\...\MiUI\MiUI.csproj'
dotnet test tools\Designer\GTABridge.Designer.Tests\GTABridge.Designer.Tests.csproj
```

The real-project tests skip themselves when `GTABRIDGE_DESIGNER_PROJECT` is not set: CI has no
plugin to build. They check that the form loads, that the toolbox adds a `UiKit` control, that a
form with a list exposes `Items` with the string collection editor, that **saving the real form
without edits leaves its file identical**, that a changed property is written to a copy of it, that a
control added from the toolbox is written to another copy (including a `SurfaceColor` change, so a
per-control color is serialized only when it was set), that a moved control is written to
another copy, that `btnClose.Click` is replaced in another copy (designer line and handler method)
and that the real form is previewed with the same control count as the design root; when the
project has them, the preview test also clicks the strip of a real `UiTabControl` and sends the
mouse messages to the `UiToggle`, checks that both arrive and that the page and the state change
(the toggle's `Click` is completed through `OnClick` when another window covers the
`WindowFromPoint` check, so the result does not depend on the desktop stacking). The gated
`UiKitControlsTests` add the UiKit checks: the toolbox lists `UiComboBox`/`UiRadioGroup`/
`UiAccordion`/`UiToolTip`, the real `UiKitCatalog` loads and saves **byte-for-byte**, each new
control can be dropped from the toolbox and written to a copy, and the combo, radio, accordion and
tooltip work outside the designer. The accordion check covers the current behavior: at runtime it shrinks
to its header and the label below it moves up (and back), instead of keeping its height behind a
clipped region. A fifth gated check loads the private `Silkscreen` font from
the output `Fonts` folder, and loads `DemoForm` to assert that the designer process also sees it.
The suite has **178 tests** and runs its design sessions sequentially: WinForms and the design
surface keep process-wide state (`LicenseManager`, `TypeDescriptor`), so two surfaces must not
overlap. `AddedControls_OnAFormWithoutFields_KeepTheDesignerLayout` locks the 0.1.4 fix: the same
scenario that produced blank lines between the creations and a de-indented class brace.
`DesignerFormScaffoldTests` covers **New form**: the names the dialog accepts, the two files and
their namespace, the refusals (existing file, folder outside the project), and the generated pair
compiled, loaded on a `DesignSurface`, given a button, saved and compiled again.
The `MENUTEST` form only has tabs and labels, so the two tests that look for `btnClose`/`lblHealth`
and a compiled `Click` handler move the first child or skip themselves there; use `UiKitDemo` or
`MiUI` to run every gated check.

## Layout

```
tools/Designer/
├── GTABridge.Designer.Core/    net48, x86: command line, project host, resolver, design host, toolbox,
│                              property grid, inheritance fix, commands, undo/redo, clipboard adapter,
│                              event binding/wiring, preview, snapshot, source scanner, writer and
│                              code-behind method writer
├── GTABridge.Designer/         net48, x86, WinForms: the window (GTABridge.Designer.exe)
└── GTABridge.Designer.Tests/   net48, x86: xUnit
```

`GTABridge.dll` is loaded by reflection from the project output, never referenced at compile time,
so the designer keeps working when the SDK version changes.


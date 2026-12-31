# Scope: NativeWidget

Native low-RAM Windows desktop widget dock built with C# / WPF / .NET 8 (`net8.0-windows`).

## Ownership & Boundaries

- This directory owns the radial launcher (`App.xaml`, `MainWindow*`), all widget windows and modal dialogs (`*Window*`, `*Dialog*`, `TranslationResultPopup*`, `ScreenRegionOverlay*`, `HoverAi*`, `RoutineWindow*`), domain data models (`Models/`), and persistence, sync, OCR, and Win32 interop services (`Services/`).
- Keep offline/integration test harnesses in `../NativeWidget.RoundTripTests/` and `../NativeWidget.CalendarNetworkTests/`; release packaging scripts belong in `../scripts/` and `../packaging/`.
- Do not write runtime state, temporary logs, screenshots, or credentials into `NativeWidget/`. All per-user state belongs under `%AppData%\NativeWidget` (or `NATIVEWIDGET_DATA_DIR` during isolated test runs). Never terminate or overwrite locked binaries in `../app/` while an installed instance is running.

## Architectural & UI Invariants

- **Lightweight native stack**: Plain WPF code-behind with zero bundled browser engine and no third-party UI control frameworks.
- **Fail-safe persistence & sync**: Config, notes index, and local stores write via `AtomicFile` (`.tmp` flush + atomic replace with `.bak`). Notion sync preserves conflicting local Markdown in `.conflict-*.md` backups and never propagates destructive deletes on transient errors. Note file-attachment Markdown markers (`[📎 label](file:...)`) are part of the persisted data contract and must remain round-trip compatible.
- **Minimal dark WPF chrome (`App.xaml`)**:
  - Every scrollable view (`ScrollViewer`, `ListBox`, `RichTextBox`, multiline `TextBox`) inherits the `6px` rounded-thumb minimal `ScrollBar` (transparent track, zero `RepeatButton` arrows, vertical and horizontal orientations).
  - Form controls (`InputStyle`, `PasswordInputStyle`, `ComboBox`, `DatePicker`, `CheckBox`, `Slider`, `ContextMenu`) use dark surfaces (`#0FFFFFFF` / `#F7131217`), `1px` borders (`#18FFFFFF` resting to `#4A7DFF` focused), `8–10px` corner radii, and `4px` slider tracks with `14px` circular thumbs.
- **Iconography & typography**:
  - 100% concise, natural English across all user-facing UI strings, tooltips, status messages, and public documentation.
  - Monochrome `Segoe MDL2 Assets` glyphs or vector `Path` geometry for UI iconography — never structural color emojis or raw ASCII placeholders (`"S"`, `"x"`, `"+"`, `"..."`). Always set `ToolTip` and `AutomationProperties.Name` on icon-only buttons.
  - Apply `Typography.NumeralAlignment="Tabular"` on timers, clocks, percentages, and live counters.
- **Calibrated micro-motion**: Tactile hover, press (`0.93–0.97` scale / overlay over `120–160ms` `CubicEase`), and disabled states (`Opacity="0.40–0.45"`) across `PrimaryBtnStyle`, `SecondaryBtnStyle`, `DangerBtnStyle`, `IconBtnStyle`, and `TabIconStyle`.

## Verification Commands

Run from the repository root (`..`):

```powershell
dotnet build NativeWidget/NativeWidget.csproj
dotnet run --project NativeWidget.RoundTripTests/NativeWidget.RoundTripTests.csproj -- --render-ui
dotnet run --project NativeWidget.RoundTripTests/NativeWidget.RoundTripTests.csproj -- --hover-mode-checks
dotnet run --project NativeWidget.RoundTripTests/NativeWidget.RoundTripTests.csproj -- --codex-backend-checks
dotnet run --project NativeWidget.RoundTripTests/NativeWidget.RoundTripTests.csproj -- --codex-ui-checks
dotnet run --project NativeWidget.RoundTripTests/NativeWidget.RoundTripTests.csproj -- --routine-checks
dotnet run --project NativeWidget.RoundTripTests/NativeWidget.RoundTripTests.csproj -- --folder-search-checks
dotnet run --project NativeWidget.RoundTripTests/NativeWidget.RoundTripTests.csproj -- --sync-safety-checks
dotnet run --project NativeWidget.RoundTripTests/NativeWidget.RoundTripTests.csproj -- --time-budget-smoke
dotnet run --project NativeWidget.RoundTripTests/NativeWidget.RoundTripTests.csproj -- --end-task-check
dotnet run --project NativeWidget.CalendarNetworkTests/NativeWidget.CalendarNetworkTests.csproj
```

## Canonical References

- Architecture, storage contracts, and security rules: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- Active milestone and handoff state: [CONTEXT.md](CONTEXT.md)

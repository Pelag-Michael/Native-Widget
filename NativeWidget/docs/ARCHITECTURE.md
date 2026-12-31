# Native Widget — Architecture

Native Widget is a lightweight Windows desktop widget application built with WPF and .NET 8 (`net8.0-windows`). It provides small always-available windows for Calendar, Tasks, Notes, Timers, Focus & Time Targets, Projects, Labels, Workspace/Folder Search, Daily Routine, Quick AI (Invisible Hover), and OCR/Selection Translation.

This document describes the reusable architecture without recording machine-specific paths, account history, private workspace details, production credentials, or user data.

## Stack & UI Foundation

- .NET 8 / WPF (`net8.0-windows`)
- Plain code-behind; no MVVM framework or bundled browser engine
- Shared minimalist dark resource dictionary in [`../App.xaml`](../App.xaml) providing zero-dependency `ControlTemplate`s for ultra-thin `6px` vertical/horizontal `ScrollBar`s and borderless `ScrollViewer`s, `4px`-track / `14px`-thumb `Slider`s, custom vector `CheckBox`es, dark `ComboBox`/`DatePicker`/`ContextMenu` chrome, focus-ring inputs, and `120–160ms` `CubicEase` tactile button states
- Google OAuth implemented with Authorization Code + PKCE and a loopback redirect
- No credentials compiled into the application
- Per-user application data stored under `%AppData%\NativeWidget` (overridable via `NATIVEWIDGET_DATA_DIR` in isolated test runs)

## Responsibility Map

### Widget Shell, Windows & Dialogs
Entrypoint [`../App.xaml`](../App.xaml) and [`../MainWindow.xaml`](../MainWindow.xaml). Owns the compact floating dock, radial popup launcher, global Window Tools panel (pin, click-through ghost mode, taskbar shelf, global opacity, end task), singleton widget windows (`CalendarWindow`, `TasksWindow`, `NotesWindow`, `TimersWindow`, `FocusWindow`, `TranslationWindow`, `ProjectsWindow`, `LabelsWindow`, `SettingsWindow`, `WorkspaceSearchWindow`), Invisible Hover Quick AI (`HoverAiWindow*`, `HoverAiFloatingPanel`, `HoverPanelSettingsWindow`, `HoverAiShortcutsWindow`), full-screen Daily Routine board (`RoutineWindow*`), and modal dialogs (`*Dialog.xaml`). Governed by [`../AGENTS.md`](../AGENTS.md).

### Domain Models
Owned configuration and persistence DTOs in [`../Models/AppConfig.cs`](../Models/AppConfig.cs), [`../Models/HoverAiPromptPreset.cs`](../Models/HoverAiPromptPreset.cs), [`../Models/RoutineData.cs`](../Models/RoutineData.cs), and [`../Models/TimeBudget.cs`](../Models/TimeBudget.cs). Pure data contracts serialized via `System.Text.Json`; must remain backward-compatible with existing `%AppData%\NativeWidget` files. Governed by [`../AGENTS.md`](../AGENTS.md).

### Persistence, Integration & Interop Services
Local atomic file stores, Markdown/Notion converters, Google OAuth + Calendar/Tasks clients, Codex CLI app-server client, folder indexer, OCR/translation providers, and Win32 window interop under `NativeWidget/Services/`. Entrypoints include [`../Services/AtomicFile.cs`](../Services/AtomicFile.cs), [`../Services/NotesService.cs`](../Services/NotesService.cs), [`../Services/NotionSyncService.cs`](../Services/NotionSyncService.cs), [`../Services/GoogleCalendarService.cs`](../Services/GoogleCalendarService.cs), [`../Services/CodexAppServerClient.cs`](../Services/CodexAppServerClient.cs), [`../Services/FolderSearchService.cs`](../Services/FolderSearchService.cs), and [`../Services/WindowInterop.cs`](../Services/WindowInterop.cs). Governed by [`../AGENTS.md`](../AGENTS.md).

## Project Layout

```text
NativeWidget/
  AGENTS.md
  CONTEXT.md
  App.xaml(.cs)
  MainWindow*.cs / .xaml
  WidgetHeaderControls.xaml(.cs)
  CalendarWindow*
  TasksWindow*
  NotesWindow*
  TimersWindow*
  FocusWindow*
  TranslationWindow* / TranslationResultPopup*
  ProjectsWindow*
  LabelsWindow*
  WorkspaceSearchWindow*
  HoverAiWindow* / HoverAiFloatingPanel.cs / HoverAiShortcutsWindow.cs / HoverPanelSettingsWindow.cs
  RoutineWindow*
  SettingsWindow* / WidgetShortcutsView.cs
  *Dialog.xaml(.cs) / ColorTagButton.xaml(.cs) / ColorWheel.cs / ScreenRegionOverlay.xaml(.cs)
  Models/
  Services/
  docs/
```

Important service boundaries include:

- `GoogleCalendarService` / `GoogleTasksService` — Google API access with bounded transient retries
- `OAuthHelper` — PKCE + loopback OAuth flow
- `NotionSyncService` / `NotionMarkdownConverter` / `FlowDocumentMarkdownConverter` — rich-text Markdown storage and optional Notion note synchronization
- `CodexAppServerClient` / `HoverAiAppearanceStore` / `HoverAiMarkdownRenderer` / `HoverAiScreenshotStore` / `HoverDwellController` — Quick AI local Codex CLI worker protocol, isolated appearance storage (`hover-ai-appearance.json`), streaming Markdown formatting, private temp image snapshotting, and optional 1.5s dwell activation
- `NotesService` / `VocabularyService` / `TimersService` / `TimeBudgetsService` / `ProjectsService` / `LabelsService` / `RoutineStore` — local JSON and Markdown persistence
- `FolderSearchService` — background breadth-first directory indexer for `WorkspaceSearchWindow`
- `WindowSessionService` / `AppShelf` / `AutoStartService` / `WindowInterop` — widget session persistence, taskbar shelf proxy, Windows startup registration, and Win32 extended window styles

## Window Model

Each widget is an independent top-level borderless WPF `Window`. The launcher owns references to singleton-style widget windows and toggles them with `Show()` / `Hide()` so state remains alive for the process lifetime; Notes and Tasks also support independent pop-out windows tracked by `WindowSessionService`.

The launcher stays compact (`52×52`) and morphs into a `232×232` radial popup on hover. Widget windows can be pinned on top, made click-through (ghost mode, recoverable via `Ctrl+Alt+G`), shelved together behind a single taskbar proxy icon (`AppShelf`), hidden from Alt-Tab, and restored to clamped virtual-desktop bounds on startup.

## Local Data Boundary

Runtime data belongs outside the repository. The default data directory is:

```text
%AppData%\NativeWidget
```

Examples include `config.json`, `hover-ai-appearance.json`, OAuth tokens, notes, timers, time targets, labels, projects, routine cards/images, folder-search cache, saved vocabulary, and window-session state. These files must never be copied into source control, release archives, bug reports, or screenshots without deliberate redaction.

The repository `.gitignore` separately excludes credential files, private keys, local integration tokens, build output, and local experiments.

## Google Integration

Calendar and Tasks share the Google OAuth flow. Authentication uses PKCE with a loopback redirect (`http://127.0.0.1:42813/callback`). OAuth token state is cached locally under the application-data directory and refreshed when required.

The application does not contain a built-in Google client secret. Any client credentials supplied by a user are runtime configuration and must remain local.

Calendar and Tasks network operations use bounded retries for transient failures and avoid overlapping refresh passes. Invalid or revoked authorization is treated separately from transient network failure so the UI requests reconnection rather than retrying indefinitely.

## Notes and Optional Notion Sync

Notes are stored locally with an index (`notes/index.json`) plus one Markdown content file per note. Optional Notion synchronization is disabled by default and uses a runtime integration token supplied by the user.

Database identity is retained across API, network, or schema failures: these stop the sync pass instead of creating a duplicate table. With no saved identity, the service first discovers existing `NativeWidget Notes` child databases under the configured parent page. Multiple matches require an explicit Database ID in Settings. Newly created database IDs are saved before follow-up requests, and equivalent hyphenated/compact IDs do not reset the selected table.

Note/index and settings saves use a flushed temporary file plus atomic replacement with a rolling `.bak` (`AtomicFile`). `NotesService` serializes index read/modify/write transactions. Unreadable or missing indexes with surviving note files halt writes rather than overwriting with an empty list. Every differing remote body pull preserves the local Markdown in a uniquely named `.conflict-*.md` file; nested or unsupported remote blocks never overwrite existing local notes, and parent blocks containing children are never archived by the flat converter.

Long code blocks are split into bounded rich-text arrays with continuation captions so re-importing joins exact code content. Children requests are batched by block count and encoded JSON size, with a pending-upload marker saved before page creation so interrupted multi-request uploads resume pushing local content on the next pass.

## Quick AI (Invisible Hover) & Daily Routine

Enabling **Invisible hover** hides the dock and open widgets, exposing Quick AI when hovering the saved anchor (`HoverAiWindow`). Quick AI communicates with the locally installed `codex app-server` CLI over JSON-RPC stdio (`CodexAppServerClient`) in an isolated temp working directory without storing API keys. Layout bounds, colors, opacity, prompt presets, and capture settings persist separately in `hover-ai-appearance.json` so appearance edits never mutate `config.json` or shared widget brushes.

**Daily Routine** (`RoutineWindow`) renders a scalable daily/weekly schedule and checklist board framed by non-overlapping Polaroid/text cards (`RoutineCardLayout`) with optional local Windows Task Scheduler reminders (`RoutineReminderService`). All routine data and copied card images live strictly inside `%AppData%\NativeWidget\routine`.

## Folder Search

`WorkspaceSearchWindow` combines workspace item search (notes, labels, projects) with an indexed **Folders** mode. `FolderSearchService` stores configured roots and a bounded directory index (up to 100,000 entries) in `folder-search.json`. Traversal runs off the UI thread via round-robin breadth-first search across roots, skipping inaccessible folders, junctions/reparse points, `AppData`, virtual environments, dependency caches, and build directories.

## Tasks, Labels, Projects, Timers, and Focus

- **Tasks, labels, and projects**: Google Tasks data remains in Google; local labels, list tint colors, and project associations live in local side tables so UI metadata never mutates unrelated Google fields.
- **Timers**: Persistent timers store absolute Unix deadlines so countdowns survive app and machine restarts; `TimerNotifier` announces expired timers once including catch-up sweeps.
- **Focus & Time Targets**: `FocusWindow` pairs a session-local Pomodoro countdown with persistent multi-day `TimeBudget` goals stored via `TimeBudgetsService` (`time-budgets.json`).

## Translation and OCR

`TranslationService` isolates the HTTP translation/dictionary provider from capture and UI code (`TranslationWindow`, `TranslationResultPopup`). Selection capture (`GlobalSelectionService`) restores previous clipboard contents and skips password fields. Screen-region OCR uses Windows `Windows.Media.Ocr` APIs after explicit region selection via `ScreenRegionOverlay`.

## Security and Privacy Rules

1. **Never hard-code credentials.** API keys, OAuth client secrets, access/refresh tokens, and integration tokens are runtime-only data.
2. **Never commit runtime state.** `%AppData%\NativeWidget`, browser/session data, notes, and token files stay outside Git.
3. **Keep public documentation generic.** Do not record real usernames, home-directory paths, email addresses, account identifiers, or private project names.
4. **Minimize OAuth scopes.** Request only scopes required by enabled features.
5. **Treat local tokens as sensitive.** UI fields for secrets use `PasswordBox`; logs and exception messages must never print credential values.
6. **Prefer fail-safe sync behavior.** Conflicts preserve data; transient network failures never clear already-rendered content.
7. **Release from a clean checkout.** Public artifacts are built from repository source via `scripts/package-release.ps1`, never from a developer's runtime directory.

## Build, Verification, and Release

Development and automated verification from repository root:

```powershell
dotnet build NativeWidget/NativeWidget.csproj
dotnet run --project NativeWidget.RoundTripTests/NativeWidget.RoundTripTests.csproj -- --render-ui
dotnet run --project NativeWidget.CalendarNetworkTests/NativeWidget.CalendarNetworkTests.csproj
```

Public release archives (framework-dependent and self-contained `win-x64` zips with SHA-256 checksums):

```powershell
./scripts/package-release.ps1 -Version 0.1.1
```

## Maintenance Checklist

After changes affecting UI templates, integrations, persistence, or release packaging:

- build `NativeWidget` and run `NativeWidget.RoundTripTests` + `NativeWidget.CalendarNetworkTests`;
- synchronize [`../AGENTS.md`](../AGENTS.md), [`../CONTEXT.md`](../CONTEXT.md), and this document when entrypoints, boundaries, or verification flags change;
- confirm no credential or runtime-data file is staged (`git status` / `git diff`);
- verify OAuth/token values do not appear in logs;
- keep examples and documentation on generic paths and placeholder values only.

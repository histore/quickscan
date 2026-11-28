# UI Module (`QuickScan.UI`)

## Purpose & Scope
The **Presentation Layer** implements the Avalonia MVVM user interface, delivering an interactive and visually polished disk space analysis experience. It leverages `CommunityToolkit.Mvvm` for observable state binding, commands, and Dependency Injection, with 0% hardcoded user-facing strings to ensure full German and English bilingual localization.

---

## Component Structure

```text
QuickScan.UI/
├── App.axaml / App.axaml.cs
├── Program.cs
├── ViewLocator.cs
├── Converters/
│   └── PercentageWidthConverter.cs
├── Resources/
│   ├── Strings.de.axaml
│   └── Strings.en.axaml
├── Services/
│   └── LocalizationService.cs
├── ViewModels/
│   ├── BarItemViewModel.cs
│   ├── ExplorerNodeViewModel.cs
│   ├── MainViewModel.cs
│   └── ViewModelBase.cs
└── Views/
    ├── MainWindow.axaml
    └── MainWindow.axaml.cs
```

---

## Key Components

### 1. Composition Root ([`App.axaml.cs`](../../../src/QuickScan.UI/App.axaml.cs))
Initializes dependency injection via `Microsoft.Extensions.DependencyInjection`:
- Registers `IScanEngine`, `IScanCache`, `IDriveService`, `IDirectoryBrowser`, `IFileSystemLauncher`, `ILocalizationService`, `ScanService`, and `MainViewModel`.
- Disposes the `ServiceProvider` cleanly on `IClassicDesktopStyleApplicationLifetime.Exit`.

### 2. ViewModels (`ViewModels/`)
- **[`MainViewModel`](../../../src/QuickScan.UI/ViewModels/MainViewModel.cs)** (`IDisposable`):
  - Coordinates drives, explicit scan initiation, cancellation, upward navigation, sorting (`Name`, `Size`, `Items`), file details view, and tree selection synchronization.
  - Uses `PathNormalizer` for canonical path checks and updates `BarItemViewModel` tooltips dynamically on language switch.
- **[`BarItemViewModel`](../../../src/QuickScan.UI/ViewModels/BarItemViewModel.cs)**:
  - Represents an item in the proportional usage chart (`#89b4fa` for folders, `#a6e3a1` for files), exposing `TotalItemCount` (`FileCount + DirectoryCount`) and localized `TooltipDetails`.
- **[`ExplorerNodeViewModel`](../../../src/QuickScan.UI/ViewModels/ExplorerNodeViewModel.cs)**:
  - Lazy-loads sidebar child directories via `IScanCache` and `IDirectoryBrowser` without direct filesystem calls.

### 3. Views (`Views/`)
- **[`MainWindow.axaml`](../../../src/QuickScan.UI/Views/MainWindow.axaml)** & **[`MainWindow.axaml.cs`](../../../src/QuickScan.UI/Views/MainWindow.axaml.cs)**:
  - Compiled bindings (`x:DataType="vm:MainViewModel"`), keyboard shortcuts (`F9`, `Alt+Up`, `Enter`), safe observed async handlers (`FireAndForget`), and dynamic bilingual resources (`{DynamicResource ...}`).

### 4. Dynamic Localization ([`LocalizationService.cs`](../../../src/QuickScan.UI/Services/LocalizationService.cs))
- Dynamically swaps `Strings.de.axaml` and `Strings.en.axaml` in `Application.Current.Resources.MergedDictionaries` at runtime.

# Application Module (`QuickScan.Application`)

## Purpose & Scope
The **Application Layer** orchestrates system use cases and defines abstract service contracts. It bridges the pure business models of [`QuickScan.Domain`](domain.md) with external infrastructure and presentation layers, ensuring core application logic remains testable with fakes or in-memory stubs.

---

## Component Structure

```text
QuickScan.Application/
├── Contracts/
│   ├── DriveItem.cs
│   ├── IDirectoryBrowser.cs
│   ├── IDriveService.cs
│   ├── IFileSystemLauncher.cs
│   ├── ILocalizationService.cs
│   ├── IScanCache.cs
│   └── IScanEngine.cs
└── Services/
    └── ScanService.cs
```

---

## Key Contracts & Services

### 1. Service Contracts (`Contracts/`)
- **[`IScanEngine`](../../../src/QuickScan.Application/Contracts/IScanEngine.cs)**:
  ```csharp
  Task<FsEntry?> ScanDirectoryAsync(string path, IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default);
  ```
- **[`IScanCache`](../../../src/QuickScan.Application/Contracts/IScanCache.cs)**:
  ```csharp
  bool TryGet(string path, out FsEntry? entry);
  void Set(FsEntry rootEntry);
  void Invalidate(string path);
  void Clear();
  ```
- **[`IDriveService`](../../../src/QuickScan.Application/Contracts/IDriveService.cs)**:
  ```csharp
  IReadOnlyList<DriveItem> GetAvailableDrives();
  ```
- **[`IDirectoryBrowser`](../../../src/QuickScan.Application/Contracts/IDirectoryBrowser.cs)**:
  Lazily enumerates direct subdirectories without triggering a recursive scan:
  ```csharp
  IReadOnlyList<DirectoryNodeInfo> GetSubdirectories(string path);
  ```
- **[`IFileSystemLauncher`](../../../src/QuickScan.Application/Contracts/IFileSystemLauncher.cs)**:
  ```csharp
  void OpenInFileManager(string path);
  void OpenFile(string filePath);
  ```
- **[`ILocalizationService`](../../../src/QuickScan.Application/Contracts/ILocalizationService.cs)**:
  ```csharp
  string CurrentLanguage { get; }
  void SetLanguage(string languageCode);
  string GetString(string key);
  event Action? LanguageChanged;
  ```

### 2. Domain Data Transfer Records
- **[`DriveItem`](../../../src/QuickScan.Application/Contracts/DriveItem.cs)**:
  ```csharp
  public sealed record DriveItem(
      string Name,
      string RootPath,
      long TotalSizeBytes,
      long FreeSizeBytes,
      string Format);
  ```
- **[`DirectoryNodeInfo`](../../../src/QuickScan.Application/Contracts/IDirectoryBrowser.cs)**:
  ```csharp
  public sealed record DirectoryNodeInfo(string Path, string Name);
  ```

### 3. Application Services (`Services/`)
- **[`ScanService`](../../../src/QuickScan.Application/Services/ScanService.cs)** (`IDisposable`):
  Coordinates scanning, cancellation, caching, and upward navigation:
  1. Normalizes target paths via `PathNormalizer.TryNormalize`.
  2. Serves cached directory trees immediately when `forceScan == false`, cancelling any active scan under `_lock`.
  3. Cancels superseded scans cleanly without premature `CancellationTokenSource` disposal (each scan's `finally` block owns disposal).
  4. Publishes `ScanCompleted`, `ProgressChanged`, and `ScanningStateChanged` events.

---

## Architectural Invariants
- **UI & Infrastructure Agnostic**: Depends exclusively on `QuickScan.Domain`.
- **Thread-Safe Cancellation Lifecycle**: Guarded state transitions prevent double-disposal and stale scan overwrites.

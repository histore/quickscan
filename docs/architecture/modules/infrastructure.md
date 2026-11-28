# Infrastructure Module (`QuickScan.Infrastructure`)

## Purpose & Scope
The **Infrastructure Layer** provides concrete implementations of the contracts defined in [`QuickScan.Application`](application.md). It encapsulates all direct interactions with external systems: physical file system traversal, lazy directory browsing, storage drive detection, bounded in-memory caching, and hardened OS process execution.

---

## Component Structure

```text
QuickScan.Infrastructure/
├── Scanning/
│   └── FastParallelScanner.cs
└── Services/
    ├── FileSystemDirectoryBrowser.cs
    ├── InMemoryScanCache.cs
    ├── ProcessFileSystemLauncher.cs
    └── WindowsDriveService.cs
```

---

## Key Implementations

### 1. [`FastParallelScanner`](../../../src/QuickScan.Infrastructure/Scanning/FastParallelScanner.cs)
High-throughput recursive directory scanner implementing [`IScanEngine`](../../../src/QuickScan.Application/Contracts/IScanEngine.cs).
- **Concurrency Model**:
  - Uses bounded `Parallel.ForEach` (`MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount)`) on upper directory levels (`MaxParallelDepth = 2`) and sequential recursion deeper down to prevent ThreadPool oversubscription.
- **Throttled Progress Reporting**:
  - Uses atomic `Interlocked.CompareExchange` to throttle progress reports to every 250 folders or 60 ms without burst flooding.
- **Cycle & Fault Resilience**:
  - Skips `FileAttributes.ReparsePoint` (NTFS junctions / symlinks) and recovers gracefully from `UnauthorizedAccessException`, `DirectoryNotFoundException`, `IOException`, and `SecurityException`.

### 2. [`InMemoryScanCache`](../../../src/QuickScan.Infrastructure/Services/InMemoryScanCache.cs)
Thread-safe, bounded directory-tree cache implementing [`IScanCache`](../../../src/QuickScan.Application/Contracts/IScanCache.cs).
- Backed by `ConcurrentDictionary<string, FsEntry>` with `StringComparer.OrdinalIgnoreCase` and canonical `PathNormalizer` keys.
- Enforces a configurable capacity bound (`DefaultMaxEntries = 50_000`) via breadth-first directory caching and automatically purges stale descendants on refresh (`Set`) or explicit `Invalidate`.

### 3. [`FileSystemDirectoryBrowser`](../../../src/QuickScan.Infrastructure/Services/FileSystemDirectoryBrowser.cs)
Implements [`IDirectoryBrowser`](../../../src/QuickScan.Application/Contracts/IDirectoryBrowser.cs) for lazy sidebar expansion, skipping reparse points and inaccessible directories.

### 4. [`WindowsDriveService`](../../../src/QuickScan.Infrastructure/Services/WindowsDriveService.cs)
Implements [`IDriveService`](../../../src/QuickScan.Application/Contracts/IDriveService.cs) via `DriveInfo.GetDrives()`, returning ready volumes with full metrics as well as unready volumes with zeroed capacity fallbacks.

### 5. [`ProcessFileSystemLauncher`](../../../src/QuickScan.Infrastructure/Services/ProcessFileSystemLauncher.cs)
Implements [`IFileSystemLauncher`](../../../src/QuickScan.Application/Contracts/IFileSystemLauncher.cs):
- Normalizes and validates paths before launching.
- Uses `UseShellExecute = false` with discrete `ArgumentList` entries across Windows (`explorer.exe /select, <path>`), macOS (`open -R <path>`), and Linux (`xdg-open <dir>`) to prevent shell/argument injection and ensure files are revealed in the file manager rather than executed.

---

## Architectural Invariants
- **Platform Separation**: All OS/filesystem logic is isolated behind Application contracts.
- **Thread Safety**: Scanner and cache implementations are safe for concurrent access.

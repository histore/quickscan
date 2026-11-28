# Domain Module (`QuickScan.Domain`)

## Purpose & Scope
The **Domain Layer** encapsulates the foundational entities, value representations, and pure utility logic of the QuickScan Sharp system. It maintains absolute independence from external frameworks, UI toolkits, or operating system APIs, adhering strictly to Clean Architecture principles.

---

## Component Structure

```text
QuickScan.Domain/
├── Common/
│   ├── ByteSizeFormatter.cs
│   └── PathNormalizer.cs
└── Models/
    ├── FsEntry.cs
    ├── ScanProgress.cs
    ├── SortBy.cs
    └── SortOrder.cs
```

---

## Key Types & Contracts

### 1. [`FsEntry`](../../../src/QuickScan.Domain/Models/FsEntry.cs)
Hierarchical tree node representing either a file system directory or an individual file.
- **Properties**:
  - `Name`: File or folder display name (with fallback to path for drive roots).
  - `Path`: Absolute file system path.
  - `Size`: Aggregated total size in bytes (recursive sum for directories).
  - `FormattedSize`: Human-readable formatted size via `ByteSizeFormatter`.
  - `FileCount`: Total count of files contained directly and recursively (1 for a file).
  - `DirectoryCount`: Total count of subdirectories contained recursively (0 for a file).
  - `IsDirectory`: Boolean indicating if the node represents a container directory.
  - `CreatedAt` / `ModifiedAt`: Optional `DateTimeOffset?` creation and modification timestamps.
  - `Children`: Optional read-only collection of child [`FsEntry`](../../../src/QuickScan.Domain/Models/FsEntry.cs) nodes.
- **Operations**:
  - `FindEntry(string targetPath)`: Recursively locates a descendant node matching the given path with boundary-safe prefix checks.
  - `ContainsPath(string targetPath)`: Returns whether a path exists in the subtree.
  - `FillCache(IDictionary<string, FsEntry> cache)`: Recursively populates a dictionary mapping paths to entries.
  - `GetSortedChildren(SortBy sortBy, SortOrder sortOrder)`: Returns children sorted with directories grouped first by `Name`, `Size`, or `Items` (`FileCount + DirectoryCount`).

### 2. [`ScanProgress`](../../../src/QuickScan.Domain/Models/ScanProgress.cs)
Immutable record providing point-in-time metrics during an active scan:
- `CurrentPath`: The directory path currently being traversed.
- `FoldersScanned`: Running counter of processed directories.
- `FilesScanned`: Running counter of processed files.
- `BytesScanned`: Running counter of accumulated bytes.
- `IsCompleted`: Flag indicating final scan completion.
- `IsCancelled`: Flag indicating whether the scan was cancelled.

### 3. [`SortBy`](../../../src/QuickScan.Domain/Models/SortBy.cs) & [`SortOrder`](../../../src/QuickScan.Domain/Models/SortOrder.cs)
Domain enumerations defining sort criteria:
- **`SortBy`**: `Name`, `Size`, `Items`.
- **`SortOrder`**: `Ascending`, `Descending`.

### 4. [`ByteSizeFormatter`](../../../src/QuickScan.Domain/Common/ByteSizeFormatter.cs)
Utility class formatting raw byte counts into human-readable binary-unit strings (`B`, `KB`, `MB`, `GB`, `TB`, `PB`, `EB`) with rounding promotion (`1023.999 KB -> 1.00 MB`).

### 5. [`PathNormalizer`](../../../src/QuickScan.Domain/Common/PathNormalizer.cs)
Centralized canonical path normalization (`TryNormalize`, `NormalizeOrFallback`), ancestor checks (`IsSameOrAncestor`), and safe parent resolution (`GetParentPath`).

---

## Architectural Invariants
- **Zero External Dependencies**: Only depends on standard .NET runtime types (`System`, `System.Collections.Generic`, `System.IO.Path`).
- **Immutability & Safety**: `FsEntry` trees are constructed thread-safely and consumed read-only by presentation.
- **No I/O Operations**: The domain layer never performs disk access, network calls, or platform-specific operations.

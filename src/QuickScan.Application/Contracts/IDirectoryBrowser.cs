using System.Collections.Generic;

namespace QuickScan.Application.Contracts;

/// <summary>
/// Lightweight metadata record for a direct child directory entry.
/// </summary>
/// <param name="Path">Full path of the directory.</param>
/// <param name="Name">Display name of the directory.</param>
public sealed record DirectoryNodeInfo(string Path, string Name);

/// <summary>
/// Contract for lazily enumerating direct subdirectories without performing a full recursive scan.
/// </summary>
public interface IDirectoryBrowser
{
    /// <summary>
    /// Enumerates direct, accessible, non-reparse-point subdirectories ordered by name.
    /// </summary>
    /// <param name="path">Parent directory path.</param>
    /// <returns>Ordered list of direct child directories.</returns>
    IReadOnlyList<DirectoryNodeInfo> GetSubdirectories(string path);
}

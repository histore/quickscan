using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using QuickScan.Application.Contracts;
using QuickScan.Domain.Models;

namespace QuickScan.Infrastructure.Services;

/// <summary>
/// Thread-safe, bounded in-memory cache for scanned file system directory trees.
/// </summary>
public sealed class InMemoryScanCache : IScanCache
{
    /// <summary>
    /// Default maximum number of cached directory entries to prevent unbounded memory growth.
    /// </summary>
    public const int DefaultMaxEntries = 50_000;

    private readonly ConcurrentDictionary<string, FsEntry> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly int _maxEntries;
    private readonly object _writeLock = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="InMemoryScanCache"/> class.
    /// </summary>
    /// <param name="maxEntries">Maximum number of entries retained in memory.</param>
    public InMemoryScanCache(int maxEntries = DefaultMaxEntries)
    {
        if (maxEntries <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxEntries), "Maximum cache entries must be greater than zero.");
        }

        _maxEntries = maxEntries;
    }

    /// <summary>
    /// Gets the current number of cached entries.
    /// </summary>
    public int Count => _cache.Count;

    /// <inheritdoc/>
    public bool TryGet(string path, out FsEntry? entry)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            entry = null;
            return false;
        }

        var normalized = NormalizeKey(path);
        if (!string.IsNullOrEmpty(normalized) && _cache.TryGetValue(normalized, out entry))
        {
            return true;
        }

        return _cache.TryGetValue(path, out entry);
    }

    /// <inheritdoc/>
    public void Set(FsEntry rootEntry)
    {
        ArgumentNullException.ThrowIfNull(rootEntry);

        var normalizedRoot = NormalizeKey(rootEntry.Path);
        if (string.IsNullOrEmpty(normalizedRoot))
        {
            return;
        }

        // Collect directory entries breadth-first so higher-level folders are prioritized if capacity is reached.
        var entriesToCache = CollectEntriesBreadthFirst(rootEntry, _maxEntries);

        lock (_writeLock)
        {
            RemoveSubtreeCore(normalizedRoot);

            if (_cache.Count + entriesToCache.Count > _maxEntries)
            {
                _cache.Clear();
            }

            foreach (var (key, entry) in entriesToCache)
            {
                if (_cache.Count >= _maxEntries)
                {
                    break;
                }

                _cache[key] = entry;
            }
        }
    }

    /// <inheritdoc/>
    public void Invalidate(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var normalized = NormalizeKey(path);
        if (string.IsNullOrEmpty(normalized))
        {
            return;
        }

        lock (_writeLock)
        {
            RemoveSubtreeCore(normalized);
        }
    }

    /// <inheritdoc/>
    public void Clear()
    {
        lock (_writeLock)
        {
            _cache.Clear();
        }
    }

    /// <summary>
    /// Checks whether the specified path is currently present in the cache.
    /// </summary>
    public bool Contains(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var normalized = NormalizeKey(path);
        return (!string.IsNullOrEmpty(normalized) && _cache.ContainsKey(normalized)) || _cache.ContainsKey(path);
    }

    private void RemoveSubtreeCore(string normalizedRoot)
    {
        _cache.TryRemove(normalizedRoot, out _);

        var prefix = normalizedRoot.EndsWith(Path.DirectorySeparatorChar)
            ? normalizedRoot
            : normalizedRoot + Path.DirectorySeparatorChar;

        foreach (var key in _cache.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                _cache.TryRemove(key, out _);
            }
        }
    }

    private static List<(string Key, FsEntry Entry)> CollectEntriesBreadthFirst(FsEntry rootEntry, int limit)
    {
        var result = new List<(string Key, FsEntry Entry)>();
        var queue = new Queue<FsEntry>();
        queue.Enqueue(rootEntry);

        while (queue.Count > 0 && result.Count < limit)
        {
            var current = queue.Dequeue();
            var key = NormalizeKey(current.Path);
            if (!string.IsNullOrEmpty(key))
            {
                result.Add((key, current));
            }

            if (current.Children is null)
            {
                continue;
            }

            foreach (var child in current.Children)
            {
                // Only cache directories; files are accessed through their parent's Children list.
                if (child.IsDirectory)
                {
                    queue.Enqueue(child);
                }
            }
        }

        return result;
    }

    private static string NormalizeKey(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        try
        {
            var trimmed = path.Trim();
            if (trimmed.Length == 2 && trimmed[1] == ':')
            {
                trimmed += Path.DirectorySeparatorChar;
            }

            var fullPath = Path.GetFullPath(trimmed);
            var root = Path.GetPathRoot(fullPath);
            if (string.Equals(fullPath, root, StringComparison.OrdinalIgnoreCase))
            {
                return fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            }

            return fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        catch
        {
            return path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
    }
}

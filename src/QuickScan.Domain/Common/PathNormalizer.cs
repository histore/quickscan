using System;
using System.IO;

namespace QuickScan.Domain.Common;

/// <summary>
/// Provides canonical, cross-platform file system path normalization and hierarchy comparison utilities.
/// </summary>
public static class PathNormalizer
{
    /// <summary>
    /// Attempts to normalize a raw path into its canonical full form.
    /// Root drive paths retain their trailing separator (e.g. "C:\"); non-root paths omit trailing separators.
    /// </summary>
    public static bool TryNormalize(string? path, out string normalizedPath)
    {
        normalizedPath = string.Empty;
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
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
                normalizedPath = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                return true;
            }

            normalizedPath = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    /// <summary>
    /// Normalizes a path, falling back to trimming trailing separators if full-path resolution fails.
    /// </summary>
    public static string NormalizeOrFallback(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        return TryNormalize(path, out var normalized)
            ? normalized
            : path.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    /// <summary>
    /// Determines whether <paramref name="candidateAncestor"/> is equal to or an ancestor directory of <paramref name="targetPath"/>.
    /// </summary>
    public static bool IsSameOrAncestor(string candidateAncestor, string targetPath)
    {
        var normAncestor = NormalizeOrFallback(candidateAncestor);
        var normTarget = NormalizeOrFallback(targetPath);

        if (string.IsNullOrEmpty(normAncestor) || string.IsNullOrEmpty(normTarget))
        {
            return false;
        }

        if (string.Equals(normAncestor, normTarget, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var prefix = normAncestor.EndsWith(Path.DirectorySeparatorChar)
            ? normAncestor
            : normAncestor + Path.DirectorySeparatorChar;

        return normTarget.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Safely resolves the parent directory path, returning null for root or invalid paths.
    /// </summary>
    public static string? GetParentPath(string? path)
    {
        if (!TryNormalize(path, out var normalized))
        {
            return null;
        }

        try
        {
            return Path.GetDirectoryName(normalized);
        }
        catch (Exception ex) when (ex is ArgumentException or PathTooLongException)
        {
            return null;
        }
    }
}

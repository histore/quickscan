using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using QuickScan.Application.Contracts;

namespace QuickScan.Infrastructure.Services;

/// <summary>
/// File system implementation of <see cref="IDirectoryBrowser"/> that safely skips reparse points and inaccessible directories.
/// </summary>
public sealed class FileSystemDirectoryBrowser : IDirectoryBrowser
{
    /// <inheritdoc/>
    public IReadOnlyList<DirectoryNodeInfo> GetSubdirectories(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return Array.Empty<DirectoryNodeInfo>();
        }

        try
        {
            var dirInfo = new DirectoryInfo(path);
            if (!dirInfo.Exists)
            {
                return Array.Empty<DirectoryNodeInfo>();
            }

            var enumOptions = new EnumerationOptions
            {
                IgnoreInaccessible = true,
                ReturnSpecialDirectories = false,
                AttributesToSkip = FileAttributes.ReparsePoint
            };

            return dirInfo
                .EnumerateDirectories("*", enumOptions)
                .OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(d => new DirectoryNodeInfo(d.FullName, d.Name))
                .ToList();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or DirectoryNotFoundException or IOException or ArgumentException or System.Security.SecurityException)
        {
            return Array.Empty<DirectoryNodeInfo>();
        }
    }
}

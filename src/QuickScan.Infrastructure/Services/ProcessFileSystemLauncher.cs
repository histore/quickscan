using System;
using System.Diagnostics;
using System.IO;
using QuickScan.Application.Contracts;

namespace QuickScan.Infrastructure.Services;

/// <summary>
/// Launches files or directory views in the native operating system file manager.
/// </summary>
public sealed class ProcessFileSystemLauncher : IFileSystemLauncher
{
    /// <inheritdoc/>
    public void OpenInFileManager(string path)
    {
        if (!TryNormalizePath(path, out var fullPath))
        {
            return;
        }

        var isFile = File.Exists(fullPath);
        var isDirectory = !isFile && Directory.Exists(fullPath);
        if (!isFile && !isDirectory)
        {
            return;
        }

        var startInfo = BuildOpenInFileManagerStartInfo(
            fullPath,
            isFile,
            OperatingSystem.IsWindows(),
            OperatingSystem.IsMacOS(),
            OperatingSystem.IsLinux());

        if (startInfo is null)
        {
            return;
        }

        try
        {
            Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Failed to open path in file manager: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public void OpenFile(string filePath)
    {
        if (!TryNormalizePath(filePath, out var fullPath) || !File.Exists(fullPath))
        {
            return;
        }

        var startInfo = BuildOpenFileStartInfo(fullPath);
        try
        {
            Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Failed to open file: {ex.Message}");
        }
    }

    internal static ProcessStartInfo? BuildOpenInFileManagerStartInfo(
        string fullPath,
        bool isFile,
        bool isWindows,
        bool isMacOS,
        bool isLinux)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            return null;
        }

        if (isWindows)
        {
            var info = new ProcessStartInfo("explorer.exe")
            {
                UseShellExecute = false
            };

            if (isFile)
            {
                // Passing /select, and the path as discrete arguments prevents shell/argument injection.
                info.ArgumentList.Add("/select,");
                info.ArgumentList.Add(fullPath);
            }
            else
            {
                info.ArgumentList.Add(fullPath);
            }

            return info;
        }

        if (isMacOS)
        {
            var info = new ProcessStartInfo("open")
            {
                UseShellExecute = false
            };

            if (isFile)
            {
                info.ArgumentList.Add("-R");
            }

            info.ArgumentList.Add(fullPath);
            return info;
        }

        if (isLinux)
        {
            var target = isFile ? (Path.GetDirectoryName(fullPath) ?? fullPath) : fullPath;
            var info = new ProcessStartInfo("xdg-open")
            {
                UseShellExecute = false
            };
            info.ArgumentList.Add(target);
            return info;
        }

        return null;
    }

    internal static ProcessStartInfo BuildOpenFileStartInfo(string fullPath)
    {
        return new ProcessStartInfo
        {
            FileName = fullPath,
            UseShellExecute = true
        };
    }

    private static bool TryNormalizePath(string path, out string fullPath)
    {
        fullPath = string.Empty;
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            fullPath = Path.GetFullPath(path.Trim());
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }
}

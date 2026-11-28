using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using QuickScan.Domain.Models;
using QuickScan.Infrastructure.Scanning;
using Xunit;

namespace QuickScan.Tests.Infrastructure;

public sealed class FastParallelScannerTests : IDisposable
{
    private readonly string _testDir;

    public FastParallelScannerTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "QuickScanTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testDir);
    }

    [Fact]
    public async Task ScanDirectoryAsync_WithFilesAndSubfolders_ComputesAccurateStatistics()
    {
        // Arrange
        var subDir = Path.Combine(_testDir, "sub");
        Directory.CreateDirectory(subDir);

        File.WriteAllBytes(Path.Combine(_testDir, "file1.bin"), new byte[100]);
        File.WriteAllBytes(Path.Combine(_testDir, "file2.bin"), new byte[200]);
        File.WriteAllBytes(Path.Combine(subDir, "subfile.bin"), new byte[300]);

        var scanner = new FastParallelScanner();

        // Act
        var result = await scanner.ScanDirectoryAsync(_testDir);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(600, result.Size);
        Assert.Equal(3, result.FileCount);
        Assert.Equal(1, result.DirectoryCount);
        Assert.True(result.IsDirectory);
    }

    [Fact]
    public async Task ScanDirectoryAsync_WhenCancelled_ReturnsNull()
    {
        // Arrange
        var scanner = new FastParallelScanner();
        using var cts = new CancellationTokenSource();
        cts.Cancel(); // Cancel immediately

        // Act
        var result = await scanner.ScanDirectoryAsync(_testDir, cancellationToken: cts.Token);

        // Assert
        Assert.Null(result);
    }

    private sealed class SynchronousProgress<T>(Action<T> handler) : IProgress<T>
    {
        public void Report(T value) => handler(value);
    }

    [Fact]
    public async Task ScanDirectoryAsync_WhenCompleted_ReportsIsCompletedTrue()
    {
        // Arrange
        var scanner = new FastParallelScanner();
        ScanProgress? lastProgress = null;
        var progress = new SynchronousProgress<ScanProgress>(p => lastProgress = p);

        // Act
        var result = await scanner.ScanDirectoryAsync(_testDir, progress: progress);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(lastProgress);
        Assert.True(lastProgress.IsCompleted);
        Assert.False(lastProgress.IsCancelled);
    }

    [Fact]
    public async Task ScanDirectoryAsync_WhenDirectoryDoesNotExist_ReturnsNull()
    {
        // Arrange
        var scanner = new FastParallelScanner();
        var missingPath = Path.Combine(_testDir, "does-not-exist");

        // Act
        var result = await scanner.ScanDirectoryAsync(missingPath);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task ScanDirectoryAsync_WithDeepNestedDirectories_AggregatesAllLevelsAccurately()
    {
        // Arrange: create 5 nested levels (exceeding MaxParallelDepth = 2)
        var current = _testDir;
        for (int i = 1; i <= 5; i++)
        {
            current = Path.Combine(current, $"level{i}");
            Directory.CreateDirectory(current);
            File.WriteAllBytes(Path.Combine(current, $"f{i}.bin"), new byte[100 * i]);
        }

        var scanner = new FastParallelScanner();

        // Act
        var result = await scanner.ScanDirectoryAsync(_testDir);

        // Assert: 100 + 200 + 300 + 400 + 500 = 1500 bytes, 5 files, 5 directories
        Assert.NotNull(result);
        Assert.Equal(1500, result.Size);
        Assert.Equal(5, result.FileCount);
        Assert.Equal(5, result.DirectoryCount);
    }

    [Fact]
    public async Task ScanDirectoryAsync_WithDirectorySymlinkCycle_SkipsReparsePointWithoutLooping()
    {
        // Arrange
        var subDir = Path.Combine(_testDir, "real");
        Directory.CreateDirectory(subDir);
        File.WriteAllBytes(Path.Combine(subDir, "data.bin"), new byte[256]);

        var linkPath = Path.Combine(subDir, "loop-to-root");
        try
        {
            Directory.CreateSymbolicLink(linkPath, _testDir);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            // Symlink creation requires Developer Mode or elevated privileges on Windows; skip gracefully if unavailable.
            return;
        }

        var scanner = new FastParallelScanner();

        // Act
        var result = await scanner.ScanDirectoryAsync(_testDir);

        // Assert: Must terminate and not double-count through the symlink loop
        Assert.NotNull(result);
        Assert.Equal(256, result.Size);
        Assert.Equal(1, result.FileCount);
        Assert.Equal(1, result.DirectoryCount);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_testDir))
            {
                Directory.Delete(_testDir, recursive: true);
            }
        }
        catch
        {
            // Ignore cleanup errors on temp dir
        }
    }
}
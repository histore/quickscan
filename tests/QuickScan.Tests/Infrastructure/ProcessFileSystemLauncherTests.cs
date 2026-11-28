using QuickScan.Infrastructure.Services;
using Xunit;

namespace QuickScan.Tests.Infrastructure;

public sealed class ProcessFileSystemLauncherTests
{
    [Fact]
    public void BuildOpenInFileManagerStartInfo_WindowsFile_UsesArgumentListWithoutShellExecute()
    {
        // Arrange
        var filePath = @"C:\Users\Test\my, ""weird"" file.txt";

        // Act
        var info = ProcessFileSystemLauncher.BuildOpenInFileManagerStartInfo(
            filePath, isFile: true, isWindows: true, isMacOS: false, isLinux: false);

        // Assert
        Assert.NotNull(info);
        Assert.Equal("explorer.exe", info.FileName);
        Assert.False(info.UseShellExecute);
        Assert.Equal(2, info.ArgumentList.Count);
        Assert.Equal("/select,", info.ArgumentList[0]);
        Assert.Equal(filePath, info.ArgumentList[1]);
    }

    [Fact]
    public void BuildOpenInFileManagerStartInfo_WindowsDirectory_UsesExplorerWithArgumentList()
    {
        // Arrange
        var dirPath = @"C:\Projects\QuickScan";

        // Act
        var info = ProcessFileSystemLauncher.BuildOpenInFileManagerStartInfo(
            dirPath, isFile: false, isWindows: true, isMacOS: false, isLinux: false);

        // Assert
        Assert.NotNull(info);
        Assert.Equal("explorer.exe", info.FileName);
        Assert.False(info.UseShellExecute);
        Assert.Single(info.ArgumentList);
        Assert.Equal(dirPath, info.ArgumentList[0]);
    }

    [Fact]
    public void BuildOpenInFileManagerStartInfo_MacOSFile_UsesRevealFlag()
    {
        // Arrange
        var filePath = "/Users/test/file.txt";

        // Act
        var info = ProcessFileSystemLauncher.BuildOpenInFileManagerStartInfo(
            filePath, isFile: true, isWindows: false, isMacOS: true, isLinux: false);

        // Assert
        Assert.NotNull(info);
        Assert.Equal("open", info.FileName);
        Assert.False(info.UseShellExecute);
        Assert.Equal(new[] { "-R", filePath }, info.ArgumentList);
    }

    [Fact]
    public void BuildOpenInFileManagerStartInfo_LinuxFile_OpensContainingDirectory()
    {
        // Arrange
        var filePath = @"C:\folder\file.txt";

        // Act
        var info = ProcessFileSystemLauncher.BuildOpenInFileManagerStartInfo(
            filePath, isFile: true, isWindows: false, isMacOS: false, isLinux: true);

        // Assert
        Assert.NotNull(info);
        Assert.Equal("xdg-open", info.FileName);
        Assert.False(info.UseShellExecute);
        Assert.Single(info.ArgumentList);
        Assert.Equal(@"C:\folder", info.ArgumentList[0]);
    }
}

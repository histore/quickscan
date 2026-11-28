using QuickScan.Domain.Common;
using Xunit;

namespace QuickScan.Tests.Domain;

public sealed class PathNormalizerTests
{
    [Theory]
    [InlineData("C:", @"C:\")]
    [InlineData(@"C:\", @"C:\")]
    [InlineData(@"C:\Projects\QuickScan\", @"C:\Projects\QuickScan")]
    [InlineData(@"C:\Projects\QuickScan", @"C:\Projects\QuickScan")]
    public void TryNormalize_ReturnsCanonicalPath(string input, string expected)
    {
        // Act
        var ok = PathNormalizer.TryNormalize(input, out var result);

        // Assert
        Assert.True(ok);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsSameOrAncestor_DistinguishesSiblingPrefixDirectories()
    {
        Assert.True(PathNormalizer.IsSameOrAncestor(@"C:\Projects", @"C:\Projects\QuickScan"));
        Assert.True(PathNormalizer.IsSameOrAncestor(@"C:\Projects\", @"C:\projects"));
        Assert.False(PathNormalizer.IsSameOrAncestor(@"C:\Projects", @"C:\Projects-Archive\QuickScan"));
    }

    [Fact]
    public void GetParentPath_ReturnsNullForDriveRootAndParentForSubfolder()
    {
        Assert.Null(PathNormalizer.GetParentPath(@"C:\"));
        Assert.Equal(@"C:\Projects", PathNormalizer.GetParentPath(@"C:\Projects\QuickScan"));
    }
}

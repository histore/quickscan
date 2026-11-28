using System;
using QuickScan.Domain.Models;
using QuickScan.Infrastructure.Services;
using Xunit;

namespace QuickScan.Tests.Infrastructure;

public sealed class InMemoryScanCacheTests
{
    [Fact]
    public void SetAndTryGet_WhenEntryCached_ReturnsTrueAndCorrectEntry()
    {
        // Arrange
        var cache = new InMemoryScanCache();
        var entry = new FsEntry("C:\\data", "data", 1024, true, null, null, 1, 0);

        // Act
        cache.Set(entry);
        var found = cache.TryGet("C:\\data", out var result);

        // Assert
        Assert.True(found);
        Assert.NotNull(result);
        Assert.Equal("data", result.Name);
        Assert.Equal(1024, result.Size);
    }

    [Fact]
    public void TryGet_WithTrailingSlashAndDifferentCasing_MatchesNormalizedKey()
    {
        // Arrange
        var cache = new InMemoryScanCache();
        var root = new FsEntry("C:\\", "C:\\", 1000, true, null, null, 1, 1);
        var sub = new FsEntry("C:\\Data\\Projects", "Projects", 500, true, null, null, 1, 0);
        cache.Set(root);
        cache.Set(sub);

        // Act & Assert
        Assert.True(cache.TryGet("c:", out var foundRoot));
        Assert.Equal(root, foundRoot);

        Assert.True(cache.TryGet("c:\\data\\projects\\", out var foundSub));
        Assert.Equal(sub, foundSub);
    }

    [Fact]
    public void Set_WhenRescanningDirectory_RemovesStaleDescendantEntries()
    {
        // Arrange
        var cache = new InMemoryScanCache();
        var oldSub = new FsEntry("C:\\data\\deleted-folder", "deleted-folder", 200, true, null, null, 1, 0);
        var initialRoot = new FsEntry("C:\\data", "data", 200, true, null, null, 1, 1, new[] { oldSub });
        cache.Set(initialRoot);

        Assert.True(cache.TryGet("C:\\data\\deleted-folder", out _));

        // Act: Store refreshed root without deleted-folder
        var refreshedRoot = new FsEntry("C:\\data", "data", 0, true, null, null, 0, 0, Array.Empty<FsEntry>());
        cache.Set(refreshedRoot);

        // Assert
        Assert.True(cache.TryGet("C:\\data", out var current));
        Assert.Equal(0, current!.Size);
        Assert.False(cache.TryGet("C:\\data\\deleted-folder", out _));
    }

    [Fact]
    public void Set_WhenCapacityExceeded_RespectsMaxEntriesLimit()
    {
        // Arrange
        var cache = new InMemoryScanCache(maxEntries: 2);
        var sub1 = new FsEntry("C:\\root\\sub1", "sub1", 10, true, null, null, 1, 0);
        var sub2 = new FsEntry("C:\\root\\sub2", "sub2", 20, true, null, null, 1, 0);
        var root = new FsEntry("C:\\root", "root", 30, true, null, null, 2, 2, new[] { sub1, sub2 });

        // Act
        cache.Set(root);

        // Assert
        Assert.Equal(2, cache.Count);
        Assert.True(cache.TryGet("C:\\root", out _));
    }

    [Fact]
    public void Invalidate_RemovesTargetAndDescendantsWithoutAffectingSiblings()
    {
        // Arrange
        var cache = new InMemoryScanCache();
        var sub = new FsEntry("C:\\data\\sub", "sub", 100, true, null, null, 1, 0);
        var data = new FsEntry("C:\\data", "data", 100, true, null, null, 1, 1, new[] { sub });
        var sibling = new FsEntry("C:\\data-other", "data-other", 50, true, null, null, 1, 0);

        cache.Set(data);
        cache.Set(sibling);

        // Act
        cache.Invalidate("C:\\data");

        // Assert
        Assert.False(cache.TryGet("C:\\data", out _));
        Assert.False(cache.TryGet("C:\\data\\sub", out _));
        Assert.True(cache.TryGet("C:\\data-other", out _));
    }

    [Fact]
    public void Clear_RemovesAllEntries()
    {
        // Arrange
        var cache = new InMemoryScanCache();
        var entry = new FsEntry("C:\\data", "data", 1024, true, null, null, 1, 0);
        cache.Set(entry);

        // Act
        cache.Clear();
        var found = cache.TryGet("C:\\data", out _);

        // Assert
        Assert.False(found);
        Assert.Equal(0, cache.Count);
    }
}

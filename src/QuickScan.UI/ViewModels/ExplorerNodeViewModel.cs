using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using QuickScan.Application.Contracts;

namespace QuickScan.UI.ViewModels;

/// <summary>
/// ViewModel representing a node in the directory tree sidebar.
/// </summary>
public sealed partial class ExplorerNodeViewModel : ObservableObject
{
    private readonly IScanCache _cache;
    private readonly IDirectoryBrowser _directoryBrowser;
    private bool _isExpanded;
    private bool _isSelected;
    private bool _isLoaded;

    public string Path { get; }
    public string Name { get; }
    public bool IsDirectory { get; }

    public ObservableCollection<ExplorerNodeViewModel> Children { get; } = new();

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (SetProperty(ref _isExpanded, value) && value)
            {
                EnsureChildrenLoaded();
            }
        }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public string Icon => IsDirectory ? "📁" : "📄";

    public ExplorerNodeViewModel(
        string path,
        string name,
        bool isDirectory,
        IScanCache cache,
        IDirectoryBrowser? directoryBrowser = null)
    {
        Path = path ?? throw new ArgumentNullException(nameof(path));
        var trimmed = path.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
        var fallbackFileName = System.IO.Path.GetFileName(trimmed);
        Name = !string.IsNullOrWhiteSpace(name)
            ? name
            : (!string.IsNullOrWhiteSpace(fallbackFileName) ? fallbackFileName : path);
        IsDirectory = isDirectory;
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _directoryBrowser = directoryBrowser ?? new Infrastructure.Services.FileSystemDirectoryBrowser();

        if (IsDirectory)
        {
            // Add a dummy child for expandable placeholder
            Children.Add(new ExplorerNodeViewModel(System.IO.Path.Combine(path, "__dummy__"), string.Empty, false, cache, _directoryBrowser));
        }
    }

    private void EnsureChildrenLoaded()
    {
        if (_isLoaded || !IsDirectory)
        {
            return;
        }

        _isLoaded = true;
        Children.Clear();

        // Check cache first
        if (_cache.TryGet(Path, out var cached) && cached?.Children is not null)
        {
            foreach (var child in cached.Children.Where(c => c.IsDirectory))
            {
                Children.Add(new ExplorerNodeViewModel(child.Path, child.Name, true, _cache, _directoryBrowser));
            }
            return;
        }

        // Delegate filesystem directory enumeration through the Application contract
        foreach (var subDir in _directoryBrowser.GetSubdirectories(Path))
        {
            Children.Add(new ExplorerNodeViewModel(subDir.Path, subDir.Name, true, _cache, _directoryBrowser));
        }
    }
}

using System;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using QuickScan.Application.Contracts;
using QuickScan.Domain.Models;

namespace QuickScan.UI.ViewModels;

/// <summary>
/// ViewModel representing an individual bar item in the disk usage chart.
/// </summary>
public sealed partial class BarItemViewModel : ObservableObject
{
    // Color-coded brushes matching REQ-QS-013 (#89b4fa for directories, #a6e3a1 for files)
    private static readonly IBrush FolderBrush = new SolidColorBrush(Color.FromArgb(200, 137, 180, 250));
    private static readonly IBrush FileBrush = new SolidColorBrush(Color.FromArgb(200, 166, 227, 161));
    private static readonly IBrush FolderBorderBrush = new SolidColorBrush(Color.FromArgb(255, 137, 180, 250));
    private static readonly IBrush FileBorderBrush = new SolidColorBrush(Color.FromArgb(255, 166, 227, 161));

    private readonly ILocalizationService? _localizationService;

    public FsEntry Model { get; }

    public string Path => Model.Path;
    public string Name => Model.Name;
    public long Size => Model.Size;
    public string FormattedSize => Model.FormattedSize;
    public bool IsDirectory => Model.IsDirectory;
    public long FileCount => Model.FileCount;
    public long DirectoryCount => Model.DirectoryCount;
    public long TotalItemCount => Model.FileCount + Model.DirectoryCount;

    public string Icon => IsDirectory ? "📁" : "📄";

    public double Percentage { get; }
    public string FormattedPercentage => $"{Percentage * 100:F1} %";

    /// <summary>
    /// Relative width percentage for the visual bar (0 to 100).
    /// </summary>
    public double BarWidthPercentage { get; }

    public IBrush BarBrush => IsDirectory ? FolderBrush : FileBrush;
    public IBrush BorderBrush => IsDirectory ? FolderBorderBrush : FileBorderBrush;

    public string TooltipDetails
    {
        get
        {
            var sizeLabel = GetLocalizedLabel("Header.Size");
            var foldersLabel = GetLocalizedLabel("Label.Folders");
            var filesLabel = GetLocalizedLabel("Label.Files");

            return IsDirectory
                ? $"{Name}\n{sizeLabel}: {FormattedSize}\n{foldersLabel}: {DirectoryCount:N0}\n{filesLabel}: {FileCount:N0}"
                : $"{Name}\n{sizeLabel}: {FormattedSize}";
        }
    }

    public BarItemViewModel(
        FsEntry model,
        long parentSize,
        long maxSizeInView,
        ILocalizationService? localizationService = null)
    {
        Model = model ?? throw new ArgumentNullException(nameof(model));
        _localizationService = localizationService;

        Percentage = parentSize > 0
            ? Math.Clamp((double)model.Size / parentSize, 0.0, 1.0)
            : 0.0;

        BarWidthPercentage = maxSizeInView > 0
            ? Math.Max(1.0, Math.Clamp((double)model.Size / maxSizeInView * 100.0, 0.0, 100.0))
            : 0.0;
    }

    /// <summary>
    /// Notifies the UI that localized properties (such as tooltips) should be re-evaluated.
    /// </summary>
    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(TooltipDetails));
    }

    private string GetLocalizedLabel(string key)
    {
        if (_localizationService is not null)
        {
            return _localizationService.GetString(key);
        }

        if (Avalonia.Application.Current is { } app &&
            app.TryGetResource(key, null, out var val) &&
            val is string str)
        {
            return str;
        }

        return key;
    }
}

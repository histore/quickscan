using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using QuickScan.UI.ViewModels;

namespace QuickScan.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnMainWindowLoaded;
        KeyDown += OnMainWindowKeyDown;
    }

    private void OnMainWindowLoaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.RequestFolderPicker = PickFolderAsync;
            // Scan only starts after an explicit user action (selecting a drive, picking a folder, or scanning from tree)
        }
    }

    private async Task<string?> PickFolderAsync()
    {
        string title = "Select Drive or Folder to Scan";
        if (Avalonia.Application.Current is { } app && app.TryGetResource("Dialog.Picker.Title", null, out var val) && val is string str)
        {
            title = str;
        }

        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        }).ConfigureAwait(true);

        if (folders.Count > 0)
        {
            return folders[0].Path.LocalPath;
        }

        return null;
    }

    private void OnMainWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
        {
            return;
        }

        // F9: Toggle Sidebar
        if (e.Key == Key.F9)
        {
            vm.ToggleSidebar();
            e.Handled = true;
        }
        // Alt + Up: Go Up
        else if (e.Key == Key.Up && e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            if (vm.CanGoUp)
            {
                FireAndForget(vm.GoUpAsync());
                e.Handled = true;
            }
        }
        // Enter: Navigate to selected item in main chart or scan selected node in tree
        else if (e.Key == Key.Enter)
        {
            if (vm.IsFileDetailsVisible)
            {
                vm.OpenCurrentFile();
                e.Handled = true;
            }
            else if (BarListBox.SelectedItem is BarItemViewModel barItem)
            {
                FireAndForget(vm.NavigateToItemAsync(barItem));
                e.Handled = true;
            }
            else if (vm.SelectedNode is not null && !string.IsNullOrWhiteSpace(vm.SelectedNode.Path))
            {
                FireAndForget(vm.StartScanAsync(vm.SelectedNode.Path));
                e.Handled = true;
            }
        }
    }

    private void OnBarItemTapped(object? sender, TappedEventArgs e)
    {
        // Single tap / click navigates into directory or opens file details
        if (sender is Control control && control.DataContext is BarItemViewModel item && DataContext is MainViewModel vm)
        {
            FireAndForget(vm.NavigateToItemAsync(item));
            e.Handled = true;
        }
    }

    private void OnTreeSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm && !vm.IsSynchronizingSelection)
        {
            if (e.AddedItems.Count > 0 && e.AddedItems[0] is ExplorerNodeViewModel node && !string.IsNullOrWhiteSpace(node.Path))
            {
                FireAndForget(vm.StartScanAsync(node.Path));
            }
        }
    }

    private void OnTreeNodeTapped(object? sender, TappedEventArgs e)
    {
        // Re-clicking an already selected tree node initiates scan
        if (sender is Control control && control.DataContext is ExplorerNodeViewModel node && DataContext is MainViewModel vm)
        {
            if (vm.SelectedNode == node && !string.IsNullOrWhiteSpace(node.Path))
            {
                FireAndForget(vm.StartScanAsync(node.Path));
                e.Handled = true;
            }
        }
    }

    private static void FireAndForget(Task task)
    {
        _ = task.ContinueWith(
            t => Trace.WriteLine($"Unhandled UI command error: {t.Exception?.GetBaseException().Message}"),
            TaskContinuationOptions.OnlyOnFaulted);
    }
}
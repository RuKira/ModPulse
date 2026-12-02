using System.Collections.Specialized;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ModPulse.Gui.Services;
using ModPulse.Gui.ViewModels;

namespace ModPulse.Gui;

/// <summary>The main window. View-only code: sizing, the title bar color, and a few focus conveniences.</summary>
public partial class MainWindow : Window
{
    private const int AllModsTab = 6;

    private readonly MainViewModel _viewModel;
    private readonly IGuiSettingsStore _settingsStore;

    /// <summary>For the XAML designer only.</summary>
    public MainWindow()
        : this(null!, null!) { }

    public MainWindow(MainViewModel viewModel, IGuiSettingsStore settingsStore)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _settingsStore = settingsStore;
        DataContext = viewModel;

        if (viewModel is null)
        {
            return;
        }

        var settings = viewModel.Settings;
        Width = Math.Max(MinWidth, settings.WindowWidth);
        Height = Math.Max(MinHeight, settings.WindowHeight);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (settings.WindowMaximized)
        {
            WindowState = WindowState.Maximized;
        }

        Opened += (_, _) => TintTitleBar();
        Closing += OnClosing;

        // Keep the live log scrolled to the newest line while a check runs.
        viewModel.Activity.CollectionChanged += OnActivityChanged;

        // Ctrl+F jumps to the All mods filter.
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.F && e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                FocusFilter();
                e.Handled = true;
            }
        };
    }

    private void OnActivityChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action != NotifyCollectionChangedAction.Add || e.NewItems is not { Count: > 0 } added)
        {
            return;
        }

        // Defer until the list has processed the change.
        var newest = added[^1];
        Dispatcher.UIThread.Post(
            () =>
            {
                if (RunningLog.IsEffectivelyVisible && newest is not null)
                {
                    RunningLog.ScrollIntoView(newest);
                }
            },
            DispatcherPriority.Background
        );
    }

    private void FocusFilter()
    {
        if (_viewModel.State != ViewState.Results)
        {
            return;
        }

        _viewModel.SelectedTabIndex = AllModsTab;
        Dispatcher.UIThread.Post(() =>
        {
            FilterBox.Focus();
            FilterBox.SelectAll();
        });
    }

    private void RecentButton_Click(object? sender, RoutedEventArgs e)
    {
        var flyout = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedRight };
        foreach (var path in _viewModel.RecentPaths)
        {
            flyout.Items.Add(new MenuItem { Header = path, Command = _viewModel.UseRecentCommand, CommandParameter = path });
        }

        flyout.ShowAt(RecentButton);
    }

    /// <summary>
    /// A row picked in any grid opens it in the details pane. The grids don't bind SelectedItem to the view model: each
    /// tab has its own grid, and a grid that doesn't list the selected mod would clear it.
    /// </summary>
    private void Grid_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid { SelectedItem: ModRowViewModel row })
        {
            _viewModel.SelectedMod = row;
        }
    }

    private void CloseDetails_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.SelectedMod = null;

        // Clear the grids' highlight so clicking the same row opens it again.
        foreach (var grid in this.GetVisualDescendants().OfType<DataGrid>())
        {
            grid.SelectedItem = null;
        }
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        var settings = _viewModel.Settings;
        settings.WindowMaximized = WindowState == WindowState.Maximized;
        if (WindowState == WindowState.Normal)
        {
            settings.WindowWidth = Width;
            settings.WindowHeight = Height;
        }

        _settingsStore.Save(settings);

        if (_viewModel.CheckCancelCommand.CanExecute(null))
        {
            _viewModel.CheckCancelCommand.Execute(null);
        }
    }

    // ----- Windows 11: tint the title bar to the window background -----

    private const int DwmUseImmersiveDarkMode = 20;
    private const int DwmCaptionColor = 35;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private void TintTitleBar()
    {
        if (!OperatingSystem.IsWindows() || TryGetPlatformHandle()?.Handle is not { } hwnd || hwnd == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var enabled = 1;
            _ = DwmSetWindowAttribute(hwnd, DwmUseImmersiveDarkMode, ref enabled, sizeof(int));

            // COLORREF is 0x00BBGGRR.
            if (Application.Current?.Resources.TryGetResource("Color.Window", null, out var value) == true && value is Color c)
            {
                var colorRef = c.R | (c.G << 8) | (c.B << 16);
                _ = DwmSetWindowAttribute(hwnd, DwmCaptionColor, ref colorRef, sizeof(int));
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Older Windows: keep the default title bar.
        }
    }
}

using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace WindowBookConsole;

public partial class MainWindow : Window
{
    private XboxController? controller;
    private List<GameItem> apps = new();
    private readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool loadingSettings;

    private static string RunKey => @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "WindowBookShell";

    public MainWindow()
    {
        InitializeComponent();
        clock.Tick += (_, _) => UpdateClock();
        clock.Start();
        Closed += (_, _) => { controller?.Dispose(); clock.Stop(); };
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LoadPreferences();
        RefreshApps();
        controller = new XboxController(HandleController);
        UpdateClock();
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        ClockText.Text = now.ToString("h:mm tt  •  ddd, MMM d");
        TaskbarClock.Text = now.ToString("h:mm tt");
    }

    private void HandleController(string action)
    {
        ControllerStatus.Text = "Controller: connected";
        if (action == "Y") { ToggleStart(); return; }
        if (action == "B") { StartPanel.Visibility = Visibility.Collapsed; CustomizePanel.Visibility = Visibility.Collapsed; return; }
        if (action == "X") { RefreshApps(); return; }
        if (action == "A" && StartPanel.Visibility == Visibility.Visible)
        {
            if (AppsList.SelectedItem is GameItem selected) LaunchApp(selected);
            return;
        }
        if (action == "UP" || action == "DOWN")
        {
            if (StartPanel.Visibility != Visibility.Visible) { ToggleStart(); return; }
            if (AppsList.Items.Count == 0) return;
            var delta = action == "DOWN" ? 1 : -1;
            AppsList.SelectedIndex = Math.Clamp(AppsList.SelectedIndex + delta, 0, AppsList.Items.Count - 1);
            AppsList.ScrollIntoView(AppsList.SelectedItem);
        }
    }

    private void RefreshApps()
    {
        apps = GameLibrary.Discover();
        ApplySearch();
    }

    private void ApplySearch()
    {
        if (AppsList == null) return;
        var query = SearchBox.Text.Trim();
        var filtered = string.IsNullOrWhiteSpace(query) ? apps :
            apps.Where(x => x.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        AppsList.ItemsSource = filtered;
        AppCount.Text = $"{filtered.Count} apps";
        if (filtered.Count > 0) AppsList.SelectedIndex = 0;
    }

    private void LaunchApp(GameItem item)
    {
        try { GameLibrary.Launch(item); }
        catch (Exception ex)
        {
            MessageBox.Show($"Couldn't open {item.Name}.\n\n{ex.Message}", "WindowBook", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ToggleStart()
    {
        var opening = StartPanel.Visibility != Visibility.Visible;
        StartPanel.Visibility = opening ? Visibility.Visible : Visibility.Collapsed;
        CustomizePanel.Visibility = Visibility.Collapsed;
        if (opening) { SearchBox.Focus(); if (AppsList.Items.Count > 0) AppsList.SelectedIndex = 0; }
    }

    private void Start_Click(object sender, RoutedEventArgs e) => ToggleStart();

    private void Customize_Click(object sender, RoutedEventArgs e)
    {
        var opening = CustomizePanel.Visibility != Visibility.Visible;
        CustomizePanel.Visibility = opening ? Visibility.Visible : Visibility.Collapsed;
        StartPanel.Visibility = Visibility.Collapsed;
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshApps();
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplySearch();
    private void AppsList_SelectionChanged(object sender, SelectionChangedEventArgs e) { }

    private void Wallpaper_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (WallpaperBrush == null || WallpaperChoice.SelectedIndex < 0) return;
        var palettes = new[]
        {
            new[] { Color.FromRgb(16,43,66), Color.FromRgb(21,29,59), Color.FromRgb(7,18,31) },
            new[] { Color.FromRgb(47,25,75), Color.FromRgb(26,28,66), Color.FromRgb(8,15,34) },
            new[] { Color.FromRgb(10,65,75), Color.FromRgb(12,38,59), Color.FromRgb(5,18,29) },
            new[] { Color.FromRgb(52,62,73), Color.FromRgb(30,37,49), Color.FromRgb(10,15,23) }
        };
        var colors = palettes[WallpaperChoice.SelectedIndex];
        for (int i = 0; i < 3; i++) WallpaperBrush.GradientStops[i].Color = colors[i];
        SavePreferences();
    }

    private void Accent_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (AccentChoice == null || AccentChoice.SelectedIndex < 0 || LogoBadge == null) return;
        var colors = new[] { Color.FromRgb(69,216,238), Color.FromRgb(170,117,255), Color.FromRgb(83,151,255), Color.FromRgb(89,220,154) };
        LogoBadge.Background = new SolidColorBrush(colors[AccentChoice.SelectedIndex]);
        SavePreferences();
    }

    private void Startup_Changed(object sender, RoutedEventArgs e)
    {
        if (loadingSettings || StartupCheck == null) return;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey, true);
            if (StartupCheck.IsChecked == true)
            {
                var exe = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule!.FileName!;
                key?.SetValue(RunValue, $"\"{exe}\"");
            }
            else key?.DeleteValue(RunValue, false);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Couldn't update the sign-in setting.\n\n{ex.Message}", "WindowBook", MessageBoxButton.OK, MessageBoxImage.Warning);
            loadingSettings = true;
            StartupCheck.IsChecked = false;
            loadingSettings = false;
        }
    }

    private void LoadPreferences()
    {
        loadingSettings = true;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
            StartupCheck.IsChecked = key?.GetValue(RunValue) is string;
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WindowBook", "appearance.txt");
            if (File.Exists(path))
            {
                foreach (var line in File.ReadAllLines(path))
                {
                    var parts = line.Split('=');
                    if (parts.Length != 2 || !int.TryParse(parts[1], out var value)) continue;
                    if (parts[0] == "wallpaper" && value >= 0 && value < WallpaperChoice.Items.Count) WallpaperChoice.SelectedIndex = value;
                    if (parts[0] == "accent" && value >= 0 && value < AccentChoice.Items.Count) AccentChoice.SelectedIndex = value;
                }
            }
        }
        catch { }
        finally { loadingSettings = false; }
        Wallpaper_Changed(this, new SelectionChangedEventArgs(Selector.SelectionChangedEvent, new List< object >(), new List< object >()));
        Accent_Changed(this, new SelectionChangedEventArgs(Selector.SelectionChangedEvent, new List< object >(), new List< object >()));
    }

    private void SavePreferences()
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WindowBook");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "appearance.txt"),
                $"wallpaper={WallpaperChoice.SelectedIndex}{Environment.NewLine}accent={AccentChoice.SelectedIndex}");
        }
        catch { }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void ExitShell_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            StartPanel.Visibility = Visibility.Collapsed;
            CustomizePanel.Visibility = Visibility.Collapsed;
            e.Handled = true;
        }
        else if (e.Key == Key.F1) { ToggleStart(); e.Handled = true; }
        else if (e.Key == Key.F2) { Customize_Click(this, new RoutedEventArgs()); e.Handled = true; }
        else if (e.Key == Key.Enter && StartPanel.Visibility == Visibility.Visible && AppsList.SelectedItem is GameItem item)
        {
            LaunchApp(item); e.Handled = true;
        }
    }
}
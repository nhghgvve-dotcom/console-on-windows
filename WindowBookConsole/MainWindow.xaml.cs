using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace WinBookConsole;

public partial class MainWindow : Window
{
    private XboxController? controller;
    private List<GameItem> games = new();
    private readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool loadingSettings;
    private static string RunKey => @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "WinBookShell";
    private static string DataFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinBook");
    private static string ImportedFile => Path.Combine(DataFolder, "imported-games.json");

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
        RefreshGames();
        controller = new XboxController(HandleController);
        UpdateClock();
    }

    private void UpdateClock() => ClockText.Text = DateTime.Now.ToString("h:mm tt  •  ddd, MMM d");

    private void HandleController(string action)
    {
        ControllerStatus.Text = "● XBOX CONTROLLER CONNECTED";
        if (action == "B") { StartPanel.Visibility = Visibility.Collapsed; CustomizePanel.Visibility = Visibility.Collapsed; return; }
        if (action == "Y") { CustomizePanel.Visibility = CustomizePanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; return; }
        if (action == "X") { RefreshGames(); return; }
        if (action == "A") { LaunchSelected(); return; }
        if (action is "LEFT" or "RIGHT" or "UP" or "DOWN")
        {
            if (StartPanel.Visibility != Visibility.Visible) StartPanel.Visibility = Visibility.Visible;
            if (AppsList.Items.Count == 0) return;
            var delta = action is "LEFT" or "UP" ? -1 : 1;
            AppsList.SelectedIndex = Math.Clamp(AppsList.SelectedIndex + delta, 0, AppsList.Items.Count - 1);
            AppsList.ScrollIntoView(AppsList.SelectedItem);
        }
    }

    private void RefreshGames()
    {
        games = GameLibrary.Discover().Concat(LoadImportedGames())
            .Where(g => g.Path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase) || Directory.Exists(g.Path) || File.Exists(g.Path))
            .GroupBy(g => g.Path, StringComparer.OrdinalIgnoreCase).Select(g => g.First())
            .OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase).ToList();
        ApplyGameFilter();
        AppCount.Text = $"{games.Count} games detected";
        if (games.Count > 0 && AppsList.SelectedIndex < 0) AppsList.SelectedIndex = 0;
    }

    private List<GameItem> LoadImportedGames()
    {
        try { return File.Exists(ImportedFile) ? JsonSerializer.Deserialize<List<GameItem>>(File.ReadAllText(ImportedFile)) ?? new() : new(); }
        catch { return new(); }
    }

    private void SaveImportedGames(List<GameItem> items)
    {
        Directory.CreateDirectory(DataFolder);
        File.WriteAllText(ImportedFile, JsonSerializer.Serialize(items, new JsonSerializerOptions { WriteIndented = true }));
    }

    private void ImportGames_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import game EXE files",
            Filter = "Windows game executables (*.exe)|*.exe",
            Multiselect = true,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true) return;
        var imported = LoadImportedGames();
        foreach (var path in dialog.FileNames)
        {
            if (imported.Any(g => string.Equals(g.Path, path, StringComparison.OrdinalIgnoreCase))) continue;
            imported.Add(new GameItem { Name = Path.GetFileNameWithoutExtension(path), Path = path, Source = "Imported EXE" });
        }
        SaveImportedGames(imported);
        RefreshGames();
    }

    private void LaunchSelected()
    {
        if (AppsList.SelectedItem is GameItem selected) LaunchApp(selected);
    }

    private void LaunchApp(GameItem item)
    {
        try
        {
            if (item.Path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + item.Path + "\"") { UseShellExecute = true });
                return;
            }
            if (!File.Exists(item.Path) && !Directory.Exists(item.Path))
                throw new FileNotFoundException("The game file could not be found. Import it again from its current location.", item.Path);
            Process.Start(new ProcessStartInfo(item.Path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Couldn't launch {item.Name}.\n\n{ex.Message}", "WinBook", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ToggleStart()
    {
        var opening = StartPanel.Visibility != Visibility.Visible;
        StartPanel.Visibility = opening ? Visibility.Visible : Visibility.Collapsed;
        CustomizePanel.Visibility = Visibility.Collapsed;
        if (opening) { SearchBox.Focus(); if (AppsList.Items.Count > 0) AppsList.SelectedIndex = 0; }
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        StartPanel.Visibility = Visibility.Visible;
        CustomizePanel.Visibility = Visibility.Collapsed;
        SearchBox.Focus();
        if (AppsList.Items.Count > 0 && AppsList.SelectedIndex < 0) AppsList.SelectedIndex = 0;
    }
    private void Home_Click(object sender, RoutedEventArgs e)
    {
        StartPanel.Visibility = Visibility.Visible;
        CustomizePanel.Visibility = Visibility.Collapsed;
    }
    private void Media_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Media hub is coming soon. Your game library is ready to use.", "WinBook Media");
    }
    private void Customize_Click(object sender, RoutedEventArgs e)
    {
        CustomizePanel.Visibility = CustomizePanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        StartPanel.Visibility = Visibility.Collapsed;
    }
    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshGames();
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (AppsList == null) return;
        ApplyGameFilter();
    }
    private void ApplyGameFilter()
    {
        var query = SearchBox?.Text?.Trim() ?? "";
        var filtered = string.IsNullOrWhiteSpace(query) ? games :
            games.Where(g => g.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        AppsList.ItemsSource = filtered;
        AppCount.Text = $"{filtered.Count} of {games.Count} games";
        if (filtered.Count > 0 && AppsList.SelectedIndex < 0) AppsList.SelectedIndex = 0;
    }

    private void AppsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Selected game is launched with A or Enter.
    }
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
        var colors = new[] { Color.FromRgb(69,216,238), Color.FromRgb(170,117,255), Color.FromRgb(83,151,255), Color.FromRgb(164,212,255) };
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
                key?.SetValue(RunValue, $"\\\"{exe}\\\"");
            }
            else key?.DeleteValue(RunValue, false);
        }
        catch (Exception ex) { MessageBox.Show($"Couldn't update sign-in setting.\n\n{ex.Message}", "WinBook", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
    private void LoadPreferences()
    {
        loadingSettings = true;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
            StartupCheck.IsChecked = key?.GetValue(RunValue) is string;
            var path = Path.Combine(DataFolder, "appearance.txt");
            if (File.Exists(path))
                foreach (var line in File.ReadAllLines(path))
                {
                    var parts = line.Split('=');
                    if (parts.Length != 2 || !int.TryParse(parts[1], out var value)) continue;
                    if (parts[0] == "wallpaper" && value >= 0 && value < WallpaperChoice.Items.Count) WallpaperChoice.SelectedIndex = value;
                    if (parts[0] == "accent" && value >= 0 && value < AccentChoice.Items.Count) AccentChoice.SelectedIndex = value;
                }
        }
        catch { }
        finally { loadingSettings = false; }
        Wallpaper_Changed(this, new SelectionChangedEventArgs(Selector.SelectionChangedEvent, new List<object>(), new List<object>()));
        Accent_Changed(this, new SelectionChangedEventArgs(Selector.SelectionChangedEvent, new List<object>(), new List<object>()));
    }
    private void SavePreferences()
    {
        try
        {
            Directory.CreateDirectory(DataFolder);
            File.WriteAllText(Path.Combine(DataFolder, "appearance.txt"), $"wallpaper={WallpaperChoice.SelectedIndex}{Environment.NewLine}accent={AccentChoice.SelectedIndex}");
        }
        catch { }
    }
    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void ExitShell_Click(object sender, RoutedEventArgs e) => Close();
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { StartPanel.Visibility = Visibility.Collapsed; CustomizePanel.Visibility = Visibility.Collapsed; e.Handled = true; }
        else if (e.Key == Key.F1) { ToggleStart(); e.Handled = true; }
        else if (e.Key == Key.F2) { Customize_Click(this, new RoutedEventArgs()); e.Handled = true; }
        else if (e.Key == Key.Enter) { LaunchSelected(); e.Handled = true; }
    }
}
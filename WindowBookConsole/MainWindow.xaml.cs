using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace WindowBookConsole;
public partial class MainWindow : Window
{
    private XboxController? controller;
    private List<GameItem> games = new();
    private int navIndex;
    private bool controllerSeen;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            RefreshLibrary();
            controller = new XboxController(HandleController);
            Focus();
        };
        Closed += (_, _) => controller?.Dispose();
    }

    private void HandleController(string action)
    {
        controllerSeen = true;
        ControllerStatus.Text = "● XBOX CONTROLLER CONNECTED";
        if (action == "Y") { ShowView(0); return; }
        if (action == "B") { ShowView(0); return; }
        if (action == "X") { RefreshLibrary(); return; }
        if (LibraryView.Visibility == Visibility.Visible)
        {
            if (action == "UP" || action == "LEFT") MoveGame(-1);
            if (action == "DOWN" || action == "RIGHT") MoveGame(1);
            if (action == "A") LaunchSelected();
            return;
        }
        if (HomeView.Visibility == Visibility.Visible)
        {
            if (action == "LEFT") MoveHomeGame(-1);
            if (action == "RIGHT") MoveHomeGame(1);
            if (action == "A") LaunchHomeSelected();
            if (action == "UP") ShowView(1);
            if (action == "DOWN") ShowView(2);
            return;
        }
        if (action == "UP" || action == "DOWN")
        {
            navIndex = Math.Clamp(navIndex + (action == "DOWN" ? 1 : -1), 1, 2);
            UpdateNavFocus();
        }
        if (action == "A") ShowView(navIndex);
    }

    private void MoveHomeGame(int delta)
    {
        if (HomeGamesList.Items.Count == 0) return;
        HomeGamesList.SelectedIndex = Math.Clamp(HomeGamesList.SelectedIndex + delta, 0, HomeGamesList.Items.Count - 1);
        HomeGamesList.ScrollIntoView(HomeGamesList.SelectedItem);
    }

    private void LaunchHomeSelected()
    {
        if (HomeGamesList.SelectedItem is not GameItem item) { ShowView(1); return; }
        try { GameLibrary.Launch(item); }
        catch (Exception ex) { MessageBox.Show($"Couldn't launch {item.Name}.\n\n{ex.Message}", "WindowBook Console", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void MoveGame(int delta)
    {
        if (GamesList.Items.Count == 0) return;
        GamesList.SelectedIndex = Math.Clamp(GamesList.SelectedIndex + delta, 0, GamesList.Items.Count - 1);
        GamesList.ScrollIntoView(GamesList.SelectedItem);
    }

    private void LaunchSelected()
    {
        if (GamesList.SelectedItem is not GameItem item) return;
        try { GameLibrary.Launch(item); }
        catch (Exception ex) { MessageBox.Show($"Couldn't launch {item.Name}.\n\n{ex.Message}", "WindowBook Console", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void RefreshLibrary()
    {
        games = GameLibrary.Discover();
        GamesList.ItemsSource = games;
        HomeGamesList.ItemsSource = games;
        LibraryCount.Text = $"{games.Count} Start Menu shortcuts found";
        HomeGameCount.Text = $"{games.Count} INSTALLED SHORTCUTS";
        if (games.Count > 0) { GamesList.SelectedIndex = 0; HomeGamesList.SelectedIndex = 0; }
    }

    private void ShowView(int index)
    {
        navIndex = index;
        HomeView.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        LibraryView.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        SettingsView.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
        UpdateNavFocus();
        if (index == 1 && GamesList.Items.Count > 0) GamesList.Focus();
        if (index == 0 && HomeGamesList.Items.Count > 0) HomeGamesList.Focus();
    }

    private void UpdateNavFocus() { }

    private void Nav_Click(object sender, RoutedEventArgs e) => ShowView(int.Parse((string)((Button)sender).Tag));
    private void OpenLibrary_Click(object sender, RoutedEventArgs e) => ShowView(1);
    private void PlayFeatured_Click(object sender, RoutedEventArgs e) => LaunchHomeSelected();
    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshLibrary();
    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Up: HandleController("UP"); e.Handled = true; break;
            case Key.Down: HandleController("DOWN"); e.Handled = true; break;
            case Key.Left: HandleController("LEFT"); e.Handled = true; break;
            case Key.Right: HandleController("RIGHT"); e.Handled = true; break;
            case Key.Enter: HandleController("A"); e.Handled = true; break;
            case Key.Escape: HandleController("B"); e.Handled = true; break;
            case Key.F5: HandleController("X"); e.Handled = true; break;
            case Key.Home: HandleController("Y"); e.Handled = true; break;
        }
    }
}
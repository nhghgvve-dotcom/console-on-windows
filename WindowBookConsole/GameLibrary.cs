using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace WinBookConsole;

public static class GameLibrary
{
    private static readonly string[] GameNameHints =
    {
        "game", "steam", "epic", "xbox", "minecraft", "fortnite", "roblox",
        "valorant", "riot", "ea app", "electronic arts", "battle.net", "blizzard",
        "ubisoft", "gog galaxy", "rockstar", "grand theft auto", "gta",
        "red dead", " forza", "halo", "call of duty", "overwatch", "apex legends",
        "rocket league", "fall guys", "among us", "terraria", "stardew",
        "cyberpunk", "elden ring", "the sims", "playnite", "itch"
    };

    public static List<GameItem> Discover()
    {
        var items = new List<GameItem>();
        DiscoverStartMenuGames(items);
        DiscoverSteamGames(items);
        DiscoverEpicGames(items);
        DiscoverRegisteredGames(items);
        return items.Where(x => !string.IsNullOrWhiteSpace(x.Name) && !string.IsNullOrWhiteSpace(x.Path))
            .GroupBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First()).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static bool LooksLikeGame(string name) =>
        GameNameHints.Any(h => name.Contains(h, StringComparison.OrdinalIgnoreCase));

    private static void DiscoverStartMenuGames(List<GameItem> items)
    {
        var folders = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)
        }.Where(Directory.Exists).Distinct();

        foreach (var folder in folders)
        {
            try
            {
                foreach (var file in Directory.EnumerateFiles(folder, "*.lnk", SearchOption.AllDirectories))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    if (LooksLikeGame(name))
                        items.Add(new GameItem { Name = name, Path = file, Source = "Start Menu game shortcut" });
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }
    }

    private static void DiscoverSteamGames(List<GameItem> items)
    {
        var steam = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var steamRoot = Path.Combine(steam, "Steam");
        if (Directory.Exists(steamRoot)) roots.Add(steamRoot);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var config = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
        if (File.Exists(config))
        {
            try
            {
                foreach (var line in File.ReadLines(config))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(line, @"""path""\s*""([^""]+)""");
                    if (match.Success) roots.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
                }
            }
            catch (IOException) { }
        }

        foreach (var root in roots)
        {
            var apps = Path.Combine(root, "steamapps");
            if (!Directory.Exists(apps)) continue;
            try
            {
                foreach (var manifest in Directory.EnumerateFiles(apps, "appmanifest_*.acf"))
                {
                    try
                    {
                        var text = File.ReadAllText(manifest);
                        var name = System.Text.RegularExpressions.Regex.Match(text, @"""name""\s*""([^""]+)""").Groups[1].Value;
                        var folder = System.Text.RegularExpressions.Regex.Match(text, @"""installdir""\s*""([^""]+)""").Groups[1].Value;
                        var install = Path.Combine(apps, "common", folder);
                        if (!string.IsNullOrWhiteSpace(name) && Directory.Exists(install))
                            items.Add(new GameItem { Name = name, Path = install, Source = "Steam library" });
                    }
                    catch (IOException) { }
                }
            }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static void DiscoverEpicGames(List<GameItem> items)
    {
        var manifests = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Epic", "EpicGamesLauncher", "Data", "Manifests");
        if (!Directory.Exists(manifests)) return;
        try
        {
            foreach (var file in Directory.EnumerateFiles(manifests, "*.item"))
            {
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(file));
                    var root = doc.RootElement;
                    var name = root.TryGetProperty("DisplayName", out var n) ? n.GetString() : null;
                    var location = root.TryGetProperty("InstallLocation", out var p) ? p.GetString() : null;
                    if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(location) && Directory.Exists(location))
                        items.Add(new GameItem { Name = name, Path = location, Source = "Epic Games library" });
                }
                catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
            }
        }
        catch (UnauthorizedAccessException) { }
    }

    private static void DiscoverRegisteredGames(List<GameItem> items)
    {
        string[] keys =
        {
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
            @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
        };
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        foreach (var keyPath in keys)
        {
            try
            {
                using var root = hive.OpenSubKey(keyPath);
                if (root == null) continue;
                foreach (var subName in root.GetSubKeyNames())
                {
                    try
                    {
                        using var sub = root.OpenSubKey(subName);
                        var name = sub?.GetValue("DisplayName") as string;
                        var location = sub?.GetValue("InstallLocation") as string;
                        if (string.IsNullOrWhiteSpace(name) || !LooksLikeGame(name) || string.IsNullOrWhiteSpace(location) || !Directory.Exists(location)) continue;
                        items.Add(new GameItem { Name = name, Path = location, Source = "Installed game" });
                    }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (UnauthorizedAccessException) { }
        }
    }

    public static void Launch(GameItem item) =>
        Process.Start(new ProcessStartInfo(item.Path) { UseShellExecute = true });
}
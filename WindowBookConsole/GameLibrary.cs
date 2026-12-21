using System.Diagnostics;
using System.IO;
namespace WindowBookConsole;
public static class GameLibrary
{
    public static List<GameItem> Discover()
    {
        var items = new List<GameItem>();
        var folders = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Start Menu\Programs"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs")
        }.Distinct();

        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder)) continue;
            try
            {
                foreach (var file in Directory.EnumerateFiles(folder, "*.lnk", SearchOption.AllDirectories))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    if (!string.IsNullOrWhiteSpace(name))
                        items.Add(new GameItem { Name = name, Path = file, Source = "Start Menu shortcut" });
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }
        return items.GroupBy(x => x.Path, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First()).OrderBy(x => x.Name).ToList();
    }

    public static void Launch(GameItem item) =>
        Process.Start(new ProcessStartInfo(item.Path) { UseShellExecute = true });
}

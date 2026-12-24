using System.Text.Json;

namespace PET;

internal sealed record Shortcut(string Name, string Path, string Arguments = "", bool Administrator = false)
{
    public string Mode => Administrator ? "Run as administrator" : "Run as another user";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 48 || Name.Any(char.IsControl))
            throw new InvalidDataException("Enter a shortcut name of 1–48 characters.");
        if (string.IsNullOrWhiteSpace(Path) || !System.IO.Path.IsPathFullyQualified(Path) ||
            !Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || Path.Any(char.IsControl))
            throw new InvalidDataException("Choose an executable (.exe) with a full path.");
        if (Arguments == null || Arguments.Any(char.IsControl))
            throw new InvalidDataException("Use one line for arguments.");
    }
}

internal sealed class ShortcutStore(string file)
{
    public static ShortcutStore ForUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PET", "shortcuts.json"));

    public static List<Shortcut> Defaults()
    {
        string shell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        string Edge(Environment.SpecialFolder folder) => Path.Combine(Environment.GetFolderPath(folder),
            "Microsoft", "Edge", "Application", "msedge.exe");
        string edge = Edge(Environment.SpecialFolder.ProgramFilesX86);
        if (!File.Exists(edge)) edge = Edge(Environment.SpecialFolder.ProgramFiles);
        return new()
        {
            new("Command Prompt", Path.Combine(Environment.SystemDirectory, "cmd.exe")),
            new("PowerShell", shell),
            new("PS Session", shell, "-NoExit -Command Enter-PSSession"),
            new("Edge", edge)
        };
    }

    public List<Shortcut> Load()
    {
        if (!File.Exists(file)) return Defaults();
        var apps = JsonSerializer.Deserialize<List<Shortcut>>(File.ReadAllText(file))
            ?? throw new InvalidDataException("The shortcut list is empty.");
        foreach (var app in apps)
        {
            if (app == null) throw new InvalidDataException("Invalid shortcut entry.");
            app.Validate();
        }
        return apps;
    }

    public void Save(List<Shortcut> apps)
    {
        foreach (var app in apps) app.Validate();
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(apps, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, file, true);
        }
        finally { File.Delete(temp); }
    }
}

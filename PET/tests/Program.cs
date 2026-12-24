using System.ComponentModel;
using System.Diagnostics;
using System.Security;

namespace PET.Tests;

internal static class Program
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static Account TestAccount() => new("operator", "LAB", new SecureString());

    private static void Main()
    {
        Check(Account.Parse(@"LAB\operator", "") == ("operator", "LAB"), "domain account");
        Check(Account.Parse("operator", "LAB") == ("operator", "LAB"), "separate domain");
        Check(Account.Parse("operator@example.test", "ignored") == ("operator@example.test", ""), "UPN");
        Check(Account.Parse(@".\operator", "") == ("operator", Environment.MachineName), "local account");
        Check(Account.Parse("operator", "").User == "operator", "plain username");

        using var launcher = new Launcher();
        var exe = new Shortcut("Example", @"C:\Program Files\Tools\Example.exe", "--open \"two words\"");
        int prompts = 0, rejected = 0;
        bool ok = launcher.SignIn(() => { prompts++; return TestAccount(); },
            _ => { if (prompts == 1) throw new Win32Exception(1326); },
            ex => { rejected++; return ex.NativeErrorCode == 1326 && launcher.Identity == null; });
        Check(ok && rejected == 1 && prompts == 2 && launcher.Identity == @"LAB\operator", "retry and cache");

        ProcessStartInfo? info = null;
        launcher.Launch(exe, false, IntPtr.Zero, start => info = start);
        Check(info != null && !info.UseShellExecute && info.UserName == "operator" && info.Domain == "LAB"
            && info.Password != null && info.Arguments == exe.Arguments, "alternate launch");
        launcher.Launch(exe, true, IntPtr.Zero, start => info = start);
        Check(info != null && info.UseShellExecute && info.Verb == "runas" && info.UserName == ""
            && info.Password == null, "UAC never receives cached credentials");
        try { launcher.Launch(exe, false, IntPtr.Zero, _ => throw new Win32Exception(2)); }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 2) { }
        Check(launcher.Identity != null, "missing file must not invalidate account");
        try { launcher.Launch(exe, false, IntPtr.Zero, _ => throw new Win32Exception(1326)); }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1326) { }
        Check(launcher.Identity == null, "stale password");
        Check(!launcher.SignIn(TestAccount, _ => throw new Win32Exception(1909), _ => false)
            && launcher.Identity == null, "rejected account");
        Check(!launcher.SignIn(() => null, _ => throw new Exception("validated cancellation"), _ => true),
            "cancelled sign-in");
        string folder = Path.Combine(Path.GetTempPath(), "PET-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            string path = Path.Combine(folder, "shortcuts.json");
            var store = new ShortcutStore(path);
            Check(store.Load().Count == 4, "defaults");
            store.Save(new() { exe });
            Check(store.Load().Single() == exe, "persisted shortcut");
            var edited = exe with { Administrator = true, Name = "Edited" };
            store.Save(new() { edited });
            Check(store.Load().Single() == edited, "saved mode");
            try
            {
                store.Save(new() { exe with { Path = "relative.exe" } });
                throw new Exception("relative executable accepted");
            }
            catch (InvalidDataException) { }
            Check(store.Load().Single() == edited, "failed validation preserves saved list");
            store.Save(new());
            Check(store.Load().Count == 0, "removed all");
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        Console.WriteLine("PET sign-in, launch and shortcut checks passed.");
    }
}

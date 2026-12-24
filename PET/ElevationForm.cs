using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;

namespace PET;

public partial class ElevationForm : Form
{
    private readonly Launcher launcher = new();
    private readonly ShortcutStore store = ShortcutStore.ForUser();
    private List<Shortcut> shortcuts = new();
    private readonly List<Image> icons = new();
    private ToolStripButton signIn = null!;
    private ToolStripButton forget = null!;
    private bool loadFailed;

    public ElevationForm() => InitializeComponent();

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ready = true;
        DockToolbar();
        try { shortcuts = store.Load(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            loadFailed = true;
            shortcuts = ShortcutStore.Defaults();
            Error("Unable to read %LOCALAPPDATA%\\PET\\shortcuts.json. Using defaults. Repair the file and reopen PET to edit shortcuts.", ex);
        }
        BuildToolbar();
        if (!registered) Error("Windows could not reserve desktop space. PET will float at the top of the screen.");
    }

    private void BuildToolbar()
    {
        toolbar.SuspendLayout();
        var previous = toolbar.Items.Cast<ToolStripItem>().ToArray();
        toolbar.Items.Clear();
        foreach (var item in previous) item.Dispose();
        foreach (var icon in icons) icon.Dispose();
        icons.Clear();

        ToolStripButton Button(string text, Action click, string tip)
        {
            var item = new ToolStripButton(text, null, (_, _) => click())
            {
                ToolTipText = tip, Overflow = ToolStripItemOverflow.Never
            };
            toolbar.Items.Add(item);
            return item;
        }

        var menu = new ToolStripDropDownButton("PET") { Overflow = ToolStripItemOverflow.Never };
        menu.DropDownItems.Add("Add application…", null, (_, _) => Edit(-1)).Enabled = !loadFailed;
        menu.DropDownItems.Add("Restore default shortcuts…", null, (_, _) =>
        {
            if (Confirm("Replace your shortcuts with PET's four defaults?")) Save(ShortcutStore.Defaults());
        }).Enabled = !loadFailed;
        menu.DropDownItems.Add(new ToolStripSeparator());
        menu.DropDownItems.Add("Exit PET", null, (_, _) => Close());
        toolbar.Items.Add(menu);

        Button("×", Close, "Exit PET").Alignment = ToolStripItemAlignment.Right;
        forget = Button("Forget", () => { launcher.Forget(); UpdateAccount(); }, "Forget the alternate account");
        forget.Alignment = ToolStripItemAlignment.Right;
        signIn = Button("Sign in", () =>
        {
            if (SignIn("PET shortcuts"))
                MessageBox.Show(this, $"Windows accepted {launcher.Identity}.", "PET — Signed in",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        }, "Check or change the alternate account");
        signIn.Alignment = ToolStripItemAlignment.Right;
        UpdateAccount();
        Button("+ Add", () => Edit(-1), "Add application").Enabled = !loadFailed;
        toolbar.Items.Add(new ToolStripSeparator());

        for (int i = 0; i < shortcuts.Count; i++)
        {
            int index = i;
            var app = shortcuts[i];
            var button = new ToolStripSplitButton(app.Name.Replace("&", "&&") + (app.Administrator ? " (Admin)" : ""))
            {
                ToolTipText = $"{app.Mode}\n{app.Path} {app.Arguments}",
                AccessibleName = $"{app.Name} — {app.Mode}",
                ImageScaling = ToolStripItemImageScaling.SizeToFit
            };
            try
            {
                if (!app.Path.StartsWith(@"\\") && File.Exists(app.Path))
                {
                    using var icon = System.Drawing.Icon.ExtractAssociatedIcon(app.Path);
                    if (icon != null)
                    {
                        button.Image = icon.ToBitmap();
                        icons.Add(button.Image);
                    }
                }
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or Win32Exception or UnauthorizedAccessException)
            {
                // A missing icon should not hide the shortcut.
            }
            button.ButtonClick += (_, _) => Run(app, app.Administrator);
            button.DropDownItems.Add("Run as another user", null, (_, _) => Run(app, false));
            button.DropDownItems.Add("Run as administrator (UAC)", null, (_, _) => Run(app, true));
            button.DropDownItems.Add(new ToolStripSeparator());
            button.DropDownItems.Add("Edit…", null, (_, _) => Edit(index)).Enabled = !loadFailed;
            button.DropDownItems.Add("Remove…", null, (_, _) =>
            {
                if (!Confirm($"Remove {app.Name} from the toolbar?")) return;
                var updated = new List<Shortcut>(shortcuts);
                updated.RemoveAt(index);
                Save(updated);
            }).Enabled = !loadFailed;
            toolbar.Items.Add(button);
        }
        toolbar.ResumeLayout(true);
    }

    private void Edit(int index)
    {
        using var editor = new ShortcutEditor(index < 0 ? null : shortcuts[index]);
        if (editor.ShowDialog(this) != DialogResult.OK || editor.Result == null) return;
        var updated = new List<Shortcut>(shortcuts);
        if (index < 0) updated.Add(editor.Result);
        else updated[index] = editor.Result;
        Save(updated);
    }

    private void Save(List<Shortcut> updated)
    {
        try { store.Save(updated); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Error("Unable to save your shortcuts.", ex);
            return;
        }
        shortcuts = updated;
        // Allow the item that raised Click to finish closing its menu before disposal.
        BeginInvoke(new Action(BuildToolbar));
    }

    private void UpdateAccount()
    {
        string? user = launcher.Identity;
        forget.Enabled = user != null;
        signIn.Text = user == null ? "Sign in" : (user.Length > 26 ? "…" + user[^25..] : user).Replace("&", "&&");
        signIn.ToolTipText = user == null ? "Validate an alternate Windows account" : $"Signed in as {user}. Click to switch accounts.";
    }

    private bool Retry(Win32Exception ex)
    {
        string detail = ex.NativeErrorCode switch
        {
            86 or 1317 or 1326 => "Windows rejected the username or password.",
            1385 => "This account is not allowed to sign in locally on this computer.",
            _ => ex.Message
        };
        string message = $"{detail}\n\nWindows error {ex.NativeErrorCode}.";
        if (ex.NativeErrorCode is 86 or 1317 or 1326)
            return MessageBox.Show(this, message, "PET — Sign-in failed", MessageBoxButtons.RetryCancel,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Retry;
        Error(message);
        return false;
    }

    private bool SignIn(string target)
    {
        try
        {
            return launcher.SignIn(() => WindowsSecurityDialog.Ask(Handle, target), account => account.Validate(), Retry);
        }
        catch (Exception ex)
        {
            Error("Could not complete Windows sign-in.", ex);
            return false;
        }
        finally { UpdateAccount(); }
    }

    private void Run(Shortcut app, bool administrator)
    {
        if (!File.Exists(app.Path))
        {
            Error($"Cannot find or access {app.Path}. Use the shortcut menu to edit the path.");
            return;
        }
        while (administrator || launcher.Identity != null || SignIn(app.Path))
        {
            try
            {
                launcher.Launch(app, administrator, Handle, info =>
                {
                    using var process = Process.Start(info);
                    if (process == null && !info.UseShellExecute)
                        throw new InvalidOperationException("Windows returned no process.");
                });
                return;
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { return; }
            catch (Win32Exception ex) when (!administrator && Launcher.IsAccountError(ex.NativeErrorCode))
            {
                UpdateAccount();
                if (!Retry(ex)) return;
            }
            catch (Win32Exception ex) when (!administrator && ex.NativeErrorCode == 740)
            {
                Error("This application requires elevation. Choose Run as administrator (UAC) from its menu.");
                return;
            }
            catch (Exception ex)
            {
                Error($"Could not start {app.Name}.", ex);
                return;
            }
        }
    }

    private bool Confirm(string message) => MessageBox.Show(this, message, "PET", MessageBoxButtons.YesNo,
        MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private void Error(string message, Exception? ex = null) =>
        MessageBox.Show(this, ex == null ? message : message + "\n\n" + ex.Message, "PET",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ready = false;
        Unregister();
        launcher.Dispose();
        foreach (var icon in icons) icon.Dispose();
        base.OnFormClosed(e);
    }
}

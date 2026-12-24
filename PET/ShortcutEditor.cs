namespace PET;

internal sealed class ShortcutEditor : Form
{
    private readonly TextBox nameBox = new() { Dock = DockStyle.Fill, MaxLength = 48 };
    private readonly TextBox pathBox = new() { Dock = DockStyle.Fill };
    private readonly TextBox argsBox = new() { Dock = DockStyle.Fill };
    private readonly ComboBox mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    public Shortcut? Result { get; private set; }

    public ShortcutEditor(Shortcut? app)
    {
        Text = app == null ? "PET — Add application" : "PET — Edit application";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Font;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        var grid = new TableLayoutPanel
        {
            ColumnCount = 3, RowCount = 6, AutoSize = true, Padding = new Padding(12),
            Dock = DockStyle.Fill
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, TextRenderer.MeasureText(new string('0', 46), Font).Width));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        Controls.Add(grid);

        void Field(int row, string caption, Control control)
        {
            grid.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
            grid.Controls.Add(control, 1, row);
            if (row != 1) grid.SetColumnSpan(control, 2);
        }
        Field(0, "&Name", nameBox);
        Field(1, "&Application", pathBox);
        Field(2, "Ar&guments", argsBox);
        Field(3, "&Default action", mode);
        mode.Items.AddRange(new object[] { "Run as another user", "Run as administrator (UAC)" });
        mode.SelectedIndex = app?.Administrator == true ? 1 : 0;
        nameBox.Text = app?.Name ?? "";
        pathBox.Text = app?.Path ?? "";
        argsBox.Text = app?.Arguments ?? "";

        var browse = new Button { Text = "&Browse…", AutoSize = true };
        browse.Click += (_, _) =>
        {
            using var picker = new OpenFileDialog { Filter = "Applications (*.exe)|*.exe", CheckFileExists = true, RestoreDirectory = true };
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            pathBox.Text = picker.FileName;
            if (string.IsNullOrWhiteSpace(nameBox.Text)) nameBox.Text = Path.GetFileNameWithoutExtension(picker.FileName);
        };
        grid.Controls.Add(browse, 2, 1);
        var note = new Label { Text = "Arguments are saved as plain text. Do not include passwords.", AutoSize = true };
        grid.Controls.Add(note, 0, 4);
        grid.SetColumnSpan(note, 3);
        var save = new Button { Text = "&Save", AutoSize = true };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        var actions = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right };
        actions.Controls.AddRange(new Control[] { save, cancel });
        grid.Controls.Add(actions, 0, 5);
        grid.SetColumnSpan(actions, 3);
        AcceptButton = save;
        CancelButton = cancel;
        save.Click += (_, _) =>
        {
            var entry = new Shortcut(nameBox.Text.Trim(), pathBox.Text.Trim().Trim('"'), argsBox.Text, mode.SelectedIndex == 1);
            try
            {
                entry.Validate();
                if (!File.Exists(entry.Path)) throw new InvalidDataException("The executable could not be found.");
                Result = entry;
                DialogResult = DialogResult.OK;
            }
            catch (InvalidDataException ex)
            {
                MessageBox.Show(this, ex.Message, "PET", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
    }
}

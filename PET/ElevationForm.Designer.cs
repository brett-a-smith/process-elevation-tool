namespace PET;

public partial class ElevationForm
{
    private readonly ToolStrip toolbar = new()
    {
        Dock = DockStyle.Fill, AutoSize = false, GripStyle = ToolStripGripStyle.Hidden,
        RenderMode = ToolStripRenderMode.System, BackColor = SystemColors.Control,
        CanOverflow = true, ShowItemToolTips = true, AccessibleName = "PET application toolbar"
    };

    private void InitializeComponent()
    {
        var resources = new System.ComponentModel.ComponentResourceManager(typeof(ElevationForm));
        SuspendLayout();
        Name = "ElevationForm";
        Text = "PET";
        Icon = resources.GetObject("$this.Icon") as Icon;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.Dpi;
        ShowInTaskbar = false;
        TopMost = true;
        Controls.Add(toolbar);
        ResumeLayout(true);
    }
}

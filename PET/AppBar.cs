using System.Runtime.InteropServices;

namespace PET;

public partial class ElevationForm
{
    private const int ShellCallback = 0x8001;
    private const uint NewBar = 0, RemoveBar = 1, QueryPosition = 2, SetPosition = 3,
        ActivateBar = 6, WindowPositionChanged = 9;
    private static readonly uint ExplorerStarted = RegisterWindowMessage("TaskbarCreated");
    private bool registered, positioning, ready;

    [StructLayout(LayoutKind.Sequential)]
    private struct BarData
    {
        public uint Size;
        public IntPtr Window;
        public uint Callback, Edge;
        public int Left, Top, Right, Bottom;
        public IntPtr Parameter;
    }

    [DllImport("shell32.dll")]
    private static extern UIntPtr SHAppBarMessage(uint message, ref BarData data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string name);

    private BarData Data() => new()
    {
        Size = (uint)Marshal.SizeOf<BarData>(), Window = Handle, Callback = ShellCallback, Edge = 1 // ABE_TOP
    };

    private void DockToolbar()
    {
        if (!ready || positioning || !IsHandleCreated || IsDisposed) return;
        positioning = true;
        try
        {
            var data = Data();
            if (!registered) registered = SHAppBarMessage(NewBar, ref data) != UIntPtr.Zero;
            int height = Math.Max(LogicalToDeviceUnits(34), toolbar.Font.Height + LogicalToDeviceUnits(14));
            var screen = Screen.PrimaryScreen!;
            Rectangle rect = registered ? screen.Bounds : screen.WorkingArea;
            data.Left = rect.Left;
            data.Right = rect.Right;
            data.Top = rect.Top;
            data.Bottom = rect.Top + height;
            if (registered)
            {
                SHAppBarMessage(QueryPosition, ref data);
                data.Bottom = data.Top + height;
                SHAppBarMessage(SetPosition, ref data);
            }
            Bounds = Rectangle.FromLTRB(data.Left, data.Top, data.Right, data.Bottom);
            toolbar.ImageScalingSize = LogicalToDeviceUnits(new Size(18, 18));
        }
        finally { positioning = false; }
    }

    private void Unregister()
    {
        if (!registered) return;
        registered = false;
        var data = Data();
        SHAppBarMessage(RemoveBar, ref data);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        Unregister();
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        const int WmActivate = 6, WmWindowPosChanged = 0x47, WmDisplayChange = 0x7e, WmDpiChanged = 0x2e0;
        base.WndProc(ref m);
        if (!ready || !IsHandleCreated || IsDisposed) return;
        if (ExplorerStarted != 0 && m.Msg == ExplorerStarted)
        {
            registered = false;
            DockToolbar();
        }
        else if (m.Msg == ShellCallback && registered)
        {
            if (m.WParam.ToInt64() == 1) DockToolbar(); // ABN_POSCHANGED
            if (m.WParam.ToInt64() == 2) TopMost = m.LParam == IntPtr.Zero; // ABN_FULLSCREENAPP
        }
        else if (m.Msg == WmDisplayChange || m.Msg == WmDpiChanged) DockToolbar();
        else if (registered && (m.Msg == WmActivate || m.Msg == WmWindowPosChanged))
        {
            var data = Data();
            SHAppBarMessage(m.Msg == WmActivate ? ActivateBar : WindowPositionChanged, ref data);
        }
    }
}

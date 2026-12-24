namespace PET;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var instance = new Mutex(true, @"Local\PET.Toolbar", out bool first);
        if (!first)
        {
            MessageBox.Show("PET is already running at the top of your desktop.", "PET");
            return;
        }
        Application.Run(new ElevationForm());
    }
}

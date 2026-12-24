using System;
using System.IO;
using WixSharp;
using WixSharp.CommonTasks;
using WixSharp.Controls;

namespace PetInstaller
{
    internal static class Program
    {
        private static void Main(string[] args)
        {
            if (args.Length != 1)
                throw new ArgumentException("Supply the directory containing the PET build.");
            string output = Path.GetFullPath(args[0]);
            string Artifact(string name)
            {
                string path = Path.Combine(output, name);
                if (!System.IO.File.Exists(path))
                    throw new FileNotFoundException("Build the PET application first.", path);
                return path;
            }

            var exe = new WixSharp.File(Artifact("PET.exe"))
            {
                Shortcuts = new[] { new FileShortcut("PET", "%ProgramMenu%") }
            };
            var project = new Project
            {
                Name = "PET",
                // Keep the upgrade family of the original 1.0 installer.
                GUID = new Guid("af82e7b1-c946-4d11-b7fb-cf7a6b0469a5"),
                Platform = Platform.x64,
                UI = WUI.WixUI_InstallDir,
                MajorUpgrade = MajorUpgrade.Default,
                Version = new Version("2.0.0"),
                OutFileName = "PET",
                Dirs = new[]
                {
                    new Dir(@"%ProgramFiles64%\PET", exe,
                        new WixSharp.File(Artifact("PET.dll")),
                        new WixSharp.File(Artifact("PET.deps.json")),
                        new WixSharp.File(Artifact("PET.runtimeconfig.json")))
                },
                ControlPanelInfo = new ProductInfo { Manufacturer = "PET", ProductIcon = "ui_icon.ico" }
            };
            project.RemoveDialogsBetween(NativeDialogs.WelcomeDlg, NativeDialogs.InstallDirDlg);
            Compiler.BuildMsi(project);
        }
    }
}

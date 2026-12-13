using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace Basictrap.Core
{
    public static class Setup
    {
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Basictrap";

        private static readonly string[] StudioProtocols = { "roblox-studio", "roblox-studio-auth" };

        private static readonly string[] PlayerProtocols = { "roblox", "roblox-player" };

        private static string[] Shortcuts => new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Basictrap.lnk"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Basictrap.lnk")
        };

        public static void Install()
        {
            Directory.CreateDirectory(Paths.Base);
            bool first = !File.Exists(Paths.Exe);
            string current = Environment.ProcessPath!;

            if (!string.Equals(current, Paths.Exe, StringComparison.OrdinalIgnoreCase))
            {
                var source = new FileInfo(current);
                var installed = new FileInfo(Paths.Exe);

                if (first || source.Length != installed.Length || source.LastWriteTimeUtc != installed.LastWriteTimeUtc)
                {
                    try
                    {
                        File.Copy(current, Paths.Exe, true);
                    }
                    catch (Exception ex) when (!first && ex is IOException or UnauthorizedAccessException)
                    {
                    }
                }
            }

            Flags.EnsureDefaults();

            using (var key = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                key.SetValue("DisplayName", "Basictrap");
                key.SetValue("DisplayIcon", $"{Paths.Exe},0");
                key.SetValue("DisplayVersion", "1.0.0");
                key.SetValue("Publisher", "Basictrap");
                key.SetValue("InstallLocation", Paths.Base);
                key.SetValue("UninstallString", $"\"{Paths.Exe}\" -uninstall");
                key.SetValue("NoModify", 1);
                key.SetValue("NoRepair", 1);
            }

            foreach (string protocol in PlayerProtocols)
                Register(protocol, "-player \"%1\"", true);

            if (Roblox.FindInstalled(Roblox.Studio) is not null)
                RegisterStudio();

            if (first)
            {
                foreach (string shortcut in Shortcuts)
                    CreateShortcut(shortcut);
            }
        }

        public static void RegisterStudio()
        {
            foreach (string protocol in StudioProtocols)
                Register(protocol, "-studio \"%1\"", true);

            Register("Roblox.Place", "-studio \"%1\"", false);

            foreach (string extension in new[] { ".rbxl", ".rbxlx" })
            {
                using var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{extension}");
                key.SetValue("", "Roblox.Place");
            }
        }

        private static void Register(string name, string parameters, bool protocol)
        {
            using var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{name}");

            if (protocol)
            {
                key.SetValue("", "URL: Roblox Protocol");
                key.SetValue("URL Protocol", "");
            }
            else
            {
                key.SetValue("", "Roblox Place");
            }

            using var icon = key.CreateSubKey("DefaultIcon");
            icon.SetValue("", $"{Paths.Exe},0");

            using var command = key.CreateSubKey(@"shell\open\command");
            command.SetValue("", $"\"{Paths.Exe}\" {parameters}");
        }

        private static void CreateShortcut(string path)
        {
            try
            {
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
                dynamic shortcut = shell.CreateShortcut(path);
                shortcut.TargetPath = Paths.Exe;
                shortcut.WorkingDirectory = Paths.Base;
                shortcut.Save();
            }
            catch (Exception)
            {
            }
        }

        public static void Uninstall()
        {
            foreach (string name in PlayerProtocols.Concat(StudioProtocols).Append("Roblox.Place"))
            {
                using (var command = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{name}\shell\open\command"))
                {
                    if (command?.GetValue("") is not string value || !value.Contains(Paths.Exe, StringComparison.OrdinalIgnoreCase))
                        continue;
                }

                Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{name}", false);
            }

            foreach (string shortcut in Shortcuts)
                File.Delete(shortcut);

            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);

            Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping -n 4 127.0.0.1 >nul & rmdir /s /q \"{Paths.Base}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WorkingDirectory = Path.GetTempPath()
            });
        }
    }
}

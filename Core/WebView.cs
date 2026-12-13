using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Basictrap.Core
{
    public static class WebView
    {
        private const string Client = @"Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";

        public static async Task EnsureAsync(string versionFolder, IProgress<Status> progress, CancellationToken token)
        {
            using var machine = Registry.LocalMachine.OpenSubKey($@"SOFTWARE\WOW6432Node\{Client}");
            using var user = Registry.CurrentUser.OpenSubKey($@"Software\{Client}");

            if (machine is not null || user is not null)
                return;

            string folder = Path.Combine(versionFolder, "WebView2RuntimeInstaller");
            string installer = Path.Combine(folder, "MicrosoftEdgeWebview2Setup.exe");

            if (!File.Exists(installer))
                return;

            progress.Report(new Status("Installing a Windows component", null));

            try
            {
                using var process = Process.Start(new ProcessStartInfo(installer, "/silent /install") { WorkingDirectory = folder, UseShellExecute = true });

                if (process is not null)
                    await process.WaitForExitAsync(token);
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Windows;
using Basictrap.Core;
using Basictrap.Windows;

namespace Basictrap
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += (_, args) =>
            {
                args.Handled = true;
                MessageBox.Show(args.Exception.Message, "Basictrap");
                Shutdown(1);
            };

            string first = e.Args.FirstOrDefault() ?? "";
            string data = e.Args.Skip(1).FirstOrDefault() ?? "";

            if (first == "-uninstall")
            {
                if (MessageBox.Show("Uninstall Basictrap?", "Basictrap", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    Setup.Uninstall();

                Shutdown();
                return;
            }

            Setup.Install();

            if (first == "-player")
                new ProgressWindow(Roblox.Player, data).Show();
            else if (first == "-studio")
                new ProgressWindow(Roblox.Studio, data).Show();
            else if (first.StartsWith("roblox-player:", StringComparison.OrdinalIgnoreCase) || first.StartsWith("roblox:", StringComparison.OrdinalIgnoreCase))
                new ProgressWindow(Roblox.Player, first).Show();
            else if (File.Exists(first) && Path.GetExtension(first).StartsWith(".rbxl", StringComparison.OrdinalIgnoreCase))
                new ProgressWindow(Roblox.Studio, first).Show();
            else
                new MenuWindow().Show();
        }
    }
}

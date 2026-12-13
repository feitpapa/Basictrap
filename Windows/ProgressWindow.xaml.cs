using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Basictrap.Core;

namespace Basictrap.Windows
{
    public partial class ProgressWindow : Window
    {
        private readonly Target _target;
        private readonly string _argument;
        private readonly CancellationTokenSource _cancel = new();

        public ProgressWindow(Target target, string argument)
        {
            _target = target;
            _argument = argument;
            InitializeComponent();
            Chrome.Round(this);
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var progress = new Progress<Status>(Update);
            CancellationToken token = _cancel.Token;

            try
            {
                string folder = await Task.Run(() => Roblox.PrepareAsync(_target, progress, token), token);
                await WebView.EnsureAsync(folder, progress, token);
                Flags.EnsureDefaults();

                try
                {
                    Flags.Apply(folder);
                }
                catch (UnauthorizedAccessException)
                {
                }


                if (_target == Roblox.Studio)
                    Setup.RegisterStudio();

                token.ThrowIfCancellationRequested();
                Update(new Status($"Opening {_target.Name}", null));
                CancelButton.Visibility = Visibility.Hidden;
                DateTime since = DateTime.UtcNow.AddSeconds(-5);
                await StartAsync(folder);

                if (_target == Roblox.Player && Presence.Enabled)
                {
                    Hide();
                    await Presence.RunAsync(since, IsRobloxRunning, Presence.LookupAsync, token);
                }

                Close();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                Close();
            }
            catch (Exception ex)
            {
                Bar.Visibility = Visibility.Collapsed;
                PercentText.Visibility = Visibility.Collapsed;
                StatusText.Text = ex.Message;
                CancelButton.Visibility = Visibility.Visible;
                CancelButton.Content = "Close";
                CancelButton.Click -= Cancel_Click;
                CancelButton.Click += (_, _) => Close();
            }
        }

        private void Update(Status status)
        {
            StatusText.Text = status.Text;
            Bar.IsIndeterminate = status.Progress is null;
            Bar.Value = status.Progress ?? 0;
            PercentText.Text = status.Progress is double value ? $"{value:P0}" : " ";
        }

        private async Task StartAsync(string folder)
        {
            var info = new ProcessStartInfo(Path.Combine(folder, _target.Executable)) { WorkingDirectory = folder, UseShellExecute = false };

            if (File.Exists(_argument))
            {
                info.ArgumentList.Add("-task");
                info.ArgumentList.Add("EditFile");
                info.ArgumentList.Add("-localPlaceFile");
                info.ArgumentList.Add(_argument);
            }
            else if (_argument.StartsWith("roblox", StringComparison.OrdinalIgnoreCase))
            {
                info.ArgumentList.Add(_argument);
            }

            using Process process = Process.Start(info)!;

            for (int i = 0; i < 40 && !process.HasExited; i++)
            {
                process.Refresh();

                if (process.MainWindowHandle != IntPtr.Zero)
                    break;

                await Task.Delay(250);
            }
        }

        private static bool IsRobloxRunning()
        {
            Process[] processes = Process.GetProcessesByName("RobloxPlayerBeta");

            foreach (Process process in processes)
                process.Dispose();

            return processes.Length > 0;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            CancelButton.IsEnabled = false;
            _cancel.Cancel();
        }

        private void Window_Drag(object sender, MouseButtonEventArgs e) => DragMove();

        private void Window_Closed(object? sender, EventArgs e)
        {
            _cancel.Cancel();
            Application.Current.Shutdown();
        }
    }
}

using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Basictrap.Core;

namespace Basictrap.Windows
{
    public partial class MenuWindow : Window
    {
        private bool _launching;

        public MenuWindow()
        {
            InitializeComponent();
            Chrome.Round(this);
            Rpc.IsChecked = Presence.Enabled;
            LoadAccount();
        }

        private async void LoadAccount()
        {
            Profile? profile = Account.Read();

            if (profile is null)
                return;

            string name = profile.Name;
            string cache = Path.Combine(Paths.Base, $"avatar-{profile.Id}.png");

            if (name.Length > 0)
                UserText.Text = $"Logged in as {name}";

            try
            {
                if (File.Exists(cache))
                    ShowHead(File.ReadAllBytes(cache));

                if (name.Length == 0)
                    UserText.Text = $"Logged in as {await Account.GetNameAsync(profile.Id)}";

                byte[] image = await Account.GetHeadAsync(profile.Id);
                ShowHead(image);
                File.WriteAllBytes(cache, image);
            }
            catch (Exception)
            {
            }
        }

        private void ShowHead(byte[] data)
        {
            var bitmap = new BitmapImage();
            using var stream = new MemoryStream(data);
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            Head.ImageSource = bitmap;
        }

        private void Launch(Target target)
        {
            _launching = true;
            new ProgressWindow(target, "").Show();
            Close();
        }

        private void Rpc_Click(object sender, RoutedEventArgs e) => Presence.Enabled = Rpc.IsChecked == true;

        private void Studio_Click(object sender, RoutedEventArgs e) => Launch(Roblox.Studio);

        private void Roblox_Click(object sender, RoutedEventArgs e) => Launch(Roblox.Player);

        private void Flags_Click(object sender, RoutedEventArgs e) => new FlagsWindow { Owner = this }.ShowDialog();

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_Drag(object sender, MouseButtonEventArgs e) => DragMove();

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
                Close();
        }

        private void Window_Closed(object? sender, EventArgs e)
        {
            if (!_launching)
                Application.Current.Shutdown();
        }
    }
}

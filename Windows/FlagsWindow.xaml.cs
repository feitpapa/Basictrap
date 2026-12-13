using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using Basictrap.Core;

namespace Basictrap.Windows
{
    public partial class FlagsWindow : Window
    {
        public FlagsWindow()
        {
            InitializeComponent();
            Chrome.Round(this);
            Editor.Text = Flags.Load();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Flags.Save(Editor.Text);
                Close();
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or IOException or UnauthorizedAccessException)
            {
                Note.Text = $"Could not save: {ex.Message}";
                Note.Visibility = Visibility.Visible;
            }
        }

        private void Reset_Click(object sender, RoutedEventArgs e) => Editor.Text = Flags.Defaults;

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_Drag(object sender, MouseButtonEventArgs e) => DragMove();

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
                Close();
        }
    }
}

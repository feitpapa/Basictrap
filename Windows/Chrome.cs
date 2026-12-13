using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Basictrap.Windows
{
    internal static class Chrome
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        public static void Round(Window window)
        {
            window.SourceInitialized += (_, _) =>
            {
                int round = 2;
                DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 33, ref round, sizeof(int));
            };
        }
    }
}

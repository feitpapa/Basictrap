using System;
using System.IO;

namespace Basictrap.Core
{
    public static class Paths
    {
        public static string Local => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        public static string Base { get; set; } = Path.Combine(Local, "Basictrap");
        public static string Exe => Path.Combine(Base, "Basictrap.exe");
        public static string Versions => Path.Combine(Base, "Versions");
        public static string Downloads => Path.Combine(Base, "Downloads");
        public static string Flags => Path.Combine(Base, "fastflags.json");
    }
}

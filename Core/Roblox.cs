using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Basictrap.Core
{
    public sealed record Target(string Name, string BinaryType, string Executable, IReadOnlyDictionary<string, string> Packages);

    public sealed record Status(string Text, double? Progress);

    public sealed record Package(string Name, string Hash, long Size);

    public static class Roblox
    {
        public static string[] VersionApis { get; set; } =
        {
            "https://clientsettingscdn.roblox.com/v2/client-version/",
            "https://clientsettings.roblox.com/v2/client-version/"
        };

        public static string[] Mirrors { get; set; } =
        {
            "https://setup.rbxcdn.com/",
            "https://setup-aws.rbxcdn.com/",
            "https://setup-ak.rbxcdn.com/"
        };

        public static string[] SharedRoots { get; set; } =
        {
            Path.Combine(Paths.Local, "Roblox", "Versions"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Roblox", "Versions")
        };

        private static readonly Dictionary<string, string> Common = new()
        {
            ["Libraries.zip"] = "",
            ["redist.zip"] = "",
            ["shaders.zip"] = "shaders/",
            ["ssl.zip"] = "ssl/",
            ["WebView2.zip"] = "",
            ["WebView2RuntimeInstaller.zip"] = "WebView2RuntimeInstaller/",
            ["content-avatar.zip"] = "content/avatar/",
            ["content-configs.zip"] = "content/configs/",
            ["content-fonts.zip"] = "content/fonts/",
            ["content-sky.zip"] = "content/sky/",
            ["content-sounds.zip"] = "content/sounds/",
            ["content-textures2.zip"] = "content/textures/",
            ["content-models.zip"] = "content/models/",
            ["content-textures3.zip"] = "PlatformContent/pc/textures/",
            ["content-terrain.zip"] = "PlatformContent/pc/terrain/",
            ["content-platform-fonts.zip"] = "PlatformContent/pc/fonts/",
            ["content-platform-dictionaries.zip"] = "PlatformContent/pc/shared_compression_dictionaries/",
            ["extracontent-luapackages.zip"] = "ExtraContent/LuaPackages/",
            ["extracontent-translations.zip"] = "ExtraContent/translations/",
            ["extracontent-models.zip"] = "ExtraContent/models/",
            ["extracontent-textures.zip"] = "ExtraContent/textures/",
            ["extracontent-places.zip"] = "ExtraContent/places/"
        };

        public static readonly Target Player = new("Roblox", "WindowsPlayer", "RobloxPlayerBeta.exe", With(new()
        {
            ["RobloxApp.zip"] = ""
        }));

        public static readonly Target Studio = new("Roblox Studio", "WindowsStudio64", "RobloxStudioBeta.exe", With(new()
        {
            ["RobloxStudio.zip"] = "",
            ["LibrariesQt5.zip"] = "",
            ["content-studio_svg_textures.zip"] = "content/studio_svg_textures/",
            ["content-qt_translations.zip"] = "content/qt_translations/",
            ["content-api-docs.zip"] = "content/api_docs/",
            ["extracontent-scripts.zip"] = "ExtraContent/scripts/",
            ["studiocontent-models.zip"] = "StudioContent/models/",
            ["studiocontent-textures.zip"] = "StudioContent/textures/",
            ["BuiltInPlugins.zip"] = "BuiltInPlugins/",
            ["BuiltInStandalonePlugins.zip"] = "BuiltInStandalonePlugins/",
            ["ApplicationConfig.zip"] = "ApplicationConfig/",
            ["Plugins.zip"] = "Plugins/",
            ["Qml.zip"] = "Qml/",
            ["StudioFonts.zip"] = "StudioFonts/",
            ["RibbonConfig.zip"] = "RibbonConfig/"
        }));

        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };

        private const string Marker = ".ready";

        private const string AppSettings = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n<Settings>\r\n\t<ContentFolder>content</ContentFolder>\r\n\t<BaseUrl>http://www.roblox.com</BaseUrl>\r\n</Settings>\r\n";

        private static Dictionary<string, string> With(Dictionary<string, string> own)
        {
            foreach (var pair in Common)
                own[pair.Key] = pair.Value;

            return own;
        }

        public static string? FindInstalled(Target target) =>
            SharedRoots.Prepend(Paths.Versions)
                .Where(Directory.Exists)
                .SelectMany(root => new DirectoryInfo(root).GetDirectories())
                .Where(folder => !folder.Name.EndsWith(".old") && (IsReady(folder.FullName, target) || IsShared(folder.FullName, target)))
                .OrderByDescending(folder => folder.LastWriteTimeUtc)
                .Select(folder => folder.FullName)
                .FirstOrDefault();

        private static bool IsShared(string folder, Target target) =>
            SharedRoots.Contains(Path.GetDirectoryName(folder)) &&
            File.Exists(Path.Combine(folder, target.Executable)) &&
            File.Exists(Path.Combine(folder, "AppSettings.xml"));

        private static bool IsReady(string folder, Target target) =>
            File.Exists(Path.Combine(folder, Marker)) && File.Exists(Path.Combine(folder, target.Executable));

        public static async Task<string> PrepareAsync(Target target, IProgress<Status> progress, CancellationToken token)
        {
            progress.Report(new Status("Starting", null));
            Directory.CreateDirectory(Paths.Base);

            string? installed = FindInstalled(target);
            string version;

            try
            {
                version = await GetVersionAsync(target, TimeSpan.FromSeconds(installed is null ? 10 : 2), token);
            }
            catch (Exception) when (!token.IsCancellationRequested && installed is not null)
            {
                return installed;
            }

            string? ready = FindVersion(target, version);

            if (ready is not null)
                return ready;

            using FileStream gate = await LockAsync(token);

            string? folder = FindVersion(target, version);

            if (folder is null)
            {
                folder = FreeFolder(target, version);
                await InstallAsync(target, version, folder, progress, token);
            }

            RemoveOld(target, folder);
            return folder;
        }

        private static string? FindVersion(Target target, string version)
        {
            string? own = Directory.Exists(Paths.Versions)
                ? Directory.GetDirectories(Paths.Versions, version + "*").FirstOrDefault(folder => !folder.EndsWith(".old") && IsReady(folder, target))
                : null;

            return own ?? SharedRoots.Select(root => Path.Combine(root, version)).FirstOrDefault(folder => IsShared(folder, target));
        }

        private static string FreeFolder(Target target, string version)
        {
            string folder = Path.Combine(Paths.Versions, version);

            for (int copy = 2; InUse(Path.Combine(folder, target.Executable)); copy++)
                folder = Path.Combine(Paths.Versions, $"{version}-{copy}");

            return folder;
        }

        private static bool InUse(string file)
        {
            if (!File.Exists(file))
                return false;

            try
            {
                using var stream = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                return false;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return true;
            }
        }

        private static async Task<FileStream> LockAsync(CancellationToken token)
        {
            while (true)
            {
                try
                {
                    return new FileStream(Path.Combine(Paths.Base, "install.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException)
                {
                    await Task.Delay(500, token);
                }
            }
        }

        private static async Task<string> GetVersionAsync(Target target, TimeSpan limit, CancellationToken token)
        {
            Exception? failure = null;

            foreach (string api in VersionApis)
            {
                try
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                    timeout.CancelAfter(limit);

                    string json = await Http.GetStringAsync(api + target.BinaryType, timeout.Token);
                    using var document = JsonDocument.Parse(json);
                    string version = document.RootElement.GetProperty("clientVersionUpload").GetString() ?? "";

                    if (version.StartsWith("version-") && version.Skip(8).All(char.IsLetterOrDigit))
                        return version;

                    failure = new InvalidDataException("Roblox returned an invalid version.");
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    failure = ex;
                }
            }

            throw new InvalidOperationException("Could not check the Roblox version. Check your internet.", failure);
        }

        public static List<Package> ParseManifest(string data)
        {
            string[] lines = data.Replace("\r", "").Split('\n');

            if (lines.Length == 0 || lines[0] != "v0")
                throw new InvalidDataException("Unknown Roblox manifest.");

            var packages = new List<Package>();

            for (int i = 1; i + 3 < lines.Length; i += 4)
            {
                if (lines[i].Length == 0 || lines[i] == "RobloxPlayerLauncher.exe")
                    break;

                packages.Add(new Package(lines[i], lines[i + 1].ToLowerInvariant(), long.Parse(lines[i + 2])));
            }

            return packages;
        }

        private static async Task InstallAsync(Target target, string version, string folder, IProgress<Status> progress, CancellationToken token)
        {
            string manifest = await WithMirrorsAsync(mirror => Http.GetStringAsync($"{mirror}{version}-rbxPkgManifest.txt", token), token);
            List<Package> packages = ParseManifest(manifest).Where(package => target.Packages.ContainsKey(package.Name)).ToList();

            if (packages.Count == 0)
                throw new InvalidDataException("Roblox returned no files to install.");

            Directory.CreateDirectory(Paths.Downloads);
            Directory.CreateDirectory(folder);

            long total = Math.Max(1, packages.Sum(package => package.Size));
            long done = 0;
            using var slots = new SemaphoreSlim(4);

            await Task.WhenAll(packages.Select(async package =>
            {
                await slots.WaitAsync(token);

                try
                {
                    string file = await DownloadAsync(version, package, token);
                    await Task.Run(() => Extract(file, Path.Combine(folder, target.Packages[package.Name])), token);
                    File.Delete(file);

                    long current = Interlocked.Add(ref done, package.Size);
                    progress.Report(new Status($"Installing {target.Name}", (double)current / total));
                }
                finally
                {
                    slots.Release();
                }
            }));

            File.WriteAllText(Path.Combine(folder, "AppSettings.xml"), AppSettings);

            if (!File.Exists(Path.Combine(folder, target.Executable)))
                throw new InvalidDataException("The installation is incomplete. Try again.");

            File.WriteAllText(Path.Combine(folder, Marker), target.BinaryType);
        }

        private static async Task<T> WithMirrorsAsync<T>(Func<string, Task<T>> action, CancellationToken token)
        {
            Exception? failure = null;

            foreach (string mirror in Mirrors)
            {
                try
                {
                    return await action(mirror);
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    failure = ex;
                }
            }

            throw new InvalidOperationException("Could not download Roblox. Check your internet.", failure);
        }

        private static Task<string> DownloadAsync(string version, Package package, CancellationToken token) =>
            WithMirrorsAsync(async mirror =>
            {
                string file = Path.Combine(Paths.Downloads, package.Hash);

                using (var response = await Http.GetAsync($"{mirror}{version}-{package.Name}", HttpCompletionOption.ResponseHeadersRead, token))
                {
                    response.EnsureSuccessStatusCode();
                    using var source = await response.Content.ReadAsStreamAsync(token);
                    using var destination = File.Create(file);
                    await source.CopyToAsync(destination, token);
                }

                using (var stream = File.OpenRead(file))
                using (var md5 = MD5.Create())
                {
                    string hash = Convert.ToHexString(md5.ComputeHash(stream)).ToLowerInvariant();

                    if (hash != package.Hash)
                        throw new InvalidDataException($"{package.Name} is corrupted.");
                }

                return file;
            }, token);

        public static void Extract(string archive, string destination)
        {
            string root = Path.GetFullPath(destination + Path.DirectorySeparatorChar);
            Directory.CreateDirectory(root);
            using ZipArchive zip = ZipFile.OpenRead(archive);

            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                string name = entry.FullName.Replace('\\', '/').TrimStart('/');
                string path = Path.GetFullPath(Path.Combine(root, name));

                if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (name.Length == 0 || name.EndsWith('/'))
                {
                    Directory.CreateDirectory(path);
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                entry.ExtractToFile(path, true);
            }
        }

        private static void RemoveOld(Target target, string current)
        {
            foreach (string folder in Directory.GetDirectories(Paths.Versions))
            {
                if (folder == current || !File.Exists(Path.Combine(folder, target.Executable)))
                    continue;

                try
                {
                    string trash = folder + ".old";
                    Directory.Move(folder, trash);
                    Directory.Delete(trash, true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }
        }
    }
}

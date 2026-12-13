using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Basictrap.Core
{
    public static class Flags
    {
        public const string Defaults = "{\n  \"DFFlagTextureQualityOverrideEnabled\": \"True\",\n  \"DFIntTextureQualityOverride\": \"1\",\n  \"FIntDebugForceMSAASamples\": \"1\",\n  \"FIntFRMMaxGrassDistance\": \"0\"\n}";

        public static void EnsureDefaults()
        {
            if (!File.Exists(Paths.Flags))
                Save(Defaults);
        }

        public static string Load() => File.Exists(Paths.Flags) ? File.ReadAllText(Paths.Flags) : Defaults;

        public static void Save(string text)
        {
            var options = new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text, options);
            Dictionary<string, string> flags = document.RootElement.EnumerateObject()
                .GroupBy(property => property.Name)
                .ToDictionary(group => group.Key, group => group.Last().Value.ToString());

            Directory.CreateDirectory(Paths.Base);
            File.WriteAllText(Paths.Flags, JsonSerializer.Serialize(flags, new JsonSerializerOptions { WriteIndented = true }));
        }

        public static void Apply(string versionFolder)
        {
            string folder = Path.Combine(versionFolder, "ClientSettings");
            Directory.CreateDirectory(folder);
            File.Copy(Paths.Flags, Path.Combine(folder, "ClientAppSettings.json"), true);
        }
    }
}

using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Basictrap.Core
{
    public sealed record Profile(long Id, string Name);

    public static class Account
    {
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };

        public static Profile? Read()
        {
            try
            {
                string file = Path.Combine(Paths.Local, "Roblox", "LocalStorage", "appStorage.json");
                using var document = JsonDocument.Parse(File.ReadAllText(file));

                if (!document.RootElement.TryGetProperty("UserId", out var id) || !long.TryParse(id.ToString(), out long userId) || userId <= 0)
                    return null;

                string name = document.RootElement.TryGetProperty("Username", out var username) ? username.ToString() : "";
                return new Profile(userId, name);
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException)
            {
                return null;
            }
        }

        public static async Task<string> GetNameAsync(long id)
        {
            using var document = JsonDocument.Parse(await Http.GetStringAsync($"https://users.roblox.com/v1/users/{id}"));
            return document.RootElement.GetProperty("name").GetString() ?? "";
        }

        public static async Task<byte[]> GetHeadAsync(long id)
        {
            string url = $"https://thumbnails.roblox.com/v1/users/avatar-headshot?userIds={id}&size=150x150&format=Png&isCircular=false";
            using var document = JsonDocument.Parse(await Http.GetStringAsync(url));
            string image = document.RootElement.GetProperty("data")[0].GetProperty("imageUrl").GetString() ?? "";
            return await Http.GetByteArrayAsync(image);
        }
    }
}

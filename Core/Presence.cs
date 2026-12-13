using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Basictrap.Core
{
    public sealed record Game(string Name, string Creator, string Icon);

    public static class Presence
    {
        public static string ApplicationId { get; set; } = "1533291554574176286";

        private static string Switch => Path.Combine(Paths.Base, "rpc");

        public static bool Enabled
        {
            get => File.Exists(Switch);
            set
            {
                if (value)
                {
                    Directory.CreateDirectory(Paths.Base);
                    File.WriteAllText(Switch, "");
                }
                else
                {
                    File.Delete(Switch);
                }
            }
        }

        public static string LogFolder { get; set; } = Path.Combine(Paths.Local, "Roblox", "logs");

        public static TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(2);

        public static TimeSpan Wait { get; set; } = TimeSpan.FromSeconds(20);

        private static void Note(string text)
        {
            try
            {
                File.AppendAllText(Path.Combine(Paths.Base, "rpc.log"), $"{DateTime.Now:HH:mm:ss} {text}{Environment.NewLine}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };

        private static readonly Regex Joining = new(@"! Joining game '[0-9a-fA-F\-]{36}' place (\d+) at ", RegexOptions.Compiled);

        public static long? Read(string line, long? current)
        {
            Match match = Joining.Match(line);

            if (match.Success)
                return long.Parse(match.Groups[1].Value);

            if (line.Contains("[FLog::Network] Time to disconnect replication data:") || line.Contains("[FLog::SingleSurfaceApp] leaveUGCGameInternal"))
                return null;

            return current;
        }

        public static async Task RunAsync(DateTime since, Func<bool> running, Func<long, Task<Game>> lookup, CancellationToken token)
        {
            using var instance = new Mutex(false, "Basictrap.Presence", out bool first);

            if (!first)
                return;

            using var discord = new Discord();
            string? file = null;
            long position = 0;
            var pending = new StringBuilder();
            long? place = null;
            long? shown = null;
            int missing = 0;
            string last = "";

            File.Delete(Path.Combine(Paths.Base, "rpc.log"));
            Note("Watching Roblox");

            while (!token.IsCancellationRequested && Enabled && missing < 8)
            {
                missing = running() ? 0 : missing + 1;

                try
                {
                    FileInfo? newest = Directory.Exists(LogFolder)
                        ? new DirectoryInfo(LogFolder).GetFiles("*Player*.log")
                            .Where(log => !log.Name.Contains("CrashHandler", StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(log => log.CreationTimeUtc)
                            .FirstOrDefault()
                        : null;

                    string? latest = newest is not null && (newest.CreationTimeUtc >= since || DateTime.UtcNow - since > Wait)
                        ? newest.FullName
                        : null;

                    if (latest is not null && latest != file)
                    {
                        file = latest;
                        position = 0;
                        pending.Clear();
                        place = null;
                        Note($"Reading {Path.GetFileName(file)}");
                    }

                    if (file is not null)
                    {
                        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                        stream.Position = position;
                        using var reader = new StreamReader(stream);
                        pending.Append(await reader.ReadToEndAsync());
                        position = stream.Position;

                        string text = pending.ToString();
                        int end = text.LastIndexOf('\n');

                        if (end >= 0)
                        {
                            foreach (string line in text[..end].Split('\n'))
                                place = Read(line, place);

                            pending.Remove(0, end + 1);
                        }
                    }

                    if (place != shown || !discord.Connected)
                    {
                        Game? game = null;

                        if (place is long id)
                        {
                            try
                            {
                                game = await lookup(id);
                            }
                            catch (Exception ex) when (!token.IsCancellationRequested)
                            {
                                Note($"Could not get game details: {ex.Message}");
                                game = new Game($"Place {id}", "Roblox", "");
                            }
                        }

                        if (await discord.SetAsync(ApplicationId, game, token))
                        {
                            shown = place;
                            Note(game is null ? "Discord connected, no game" : $"Sent to Discord: {game.Name}");
                        }
                        else if (last != "offline")
                        {
                            last = "offline";
                            Note("Could not connect to Discord");
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or HttpRequestException or JsonException or TaskCanceledException or TimeoutException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
                {
                    if (token.IsCancellationRequested)
                        break;

                    Note($"Error: {ex.Message}");
                }

                try
                {
                    await Task.Delay(Interval, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            Note("Stopped");
        }

        public static async Task<Game> LookupAsync(long place)
        {
            using var universeDocument = JsonDocument.Parse(await Http.GetStringAsync($"https://apis.roblox.com/universes/v1/places/{place}/universe"));
            long universe = universeDocument.RootElement.GetProperty("universeId").GetInt64();

            using var gameDocument = JsonDocument.Parse(await Http.GetStringAsync($"https://games.roblox.com/v1/games?universeIds={universe}"));
            JsonElement game = gameDocument.RootElement.GetProperty("data")[0];

            using var iconDocument = JsonDocument.Parse(await Http.GetStringAsync($"https://thumbnails.roblox.com/v1/games/icons?universeIds={universe}&size=512x512&format=Png&isCircular=false"));
            string icon = iconDocument.RootElement.GetProperty("data")[0].GetProperty("imageUrl").GetString() ?? "";

            return new Game(game.GetProperty("name").GetString() ?? "Roblox", game.GetProperty("creator").GetProperty("name").GetString() ?? "Roblox", icon);
        }

        private sealed class Discord : IDisposable
        {
            private NamedPipeClientStream? _pipe;

            public bool Connected => _pipe?.IsConnected == true;

            public async Task<bool> SetAsync(string application, Game? game, CancellationToken token)
            {
                if (application.Length == 0)
                    return false;

                using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(TimeSpan.FromSeconds(5));

                try
                {
                    if (!Connected && !await ConnectAsync(application, limit.Token))
                        return false;

                    object? activity = game is null ? null : new
                    {
                        details = Fit(game.Name),
                        state = Fit($"by {game.Creator}"),
                        timestamps = new { start = DateTimeOffset.UtcNow.ToUnixTimeSeconds() },
                        assets = game.Icon.Length == 0 ? null : new { large_image = game.Icon, large_text = Fit(game.Name) }
                    };

                    await SendAsync(1, new { cmd = "SET_ACTIVITY", args = new { pid = Environment.ProcessId, activity }, nonce = Guid.NewGuid().ToString() }, limit.Token);
                    return true;
                }
                catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException)
                {
                    Dispose();
                    return false;
                }
            }

            private static string Fit(string text) => text.Length > 128 ? text[..128] : text.PadRight(2);

            private async Task<bool> ConnectAsync(string application, CancellationToken token)
            {
                Dispose();

                for (int i = 0; i < 10; i++)
                {
                    var pipe = new NamedPipeClientStream(".", $"discord-ipc-{i}", PipeDirection.InOut, PipeOptions.Asynchronous);

                    try
                    {
                        await pipe.ConnectAsync(100, token);
                        _pipe = pipe;
                        await SendAsync(0, new { v = 1, client_id = application }, token);
                        return true;
                    }
                    catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
                    {
                        pipe.Dispose();
                        _pipe = null;
                    }
                }

                return false;
            }

            private async Task SendAsync(int code, object payload, CancellationToken token)
            {
                byte[] body = JsonSerializer.SerializeToUtf8Bytes(payload);
                byte[] frame = new byte[8 + body.Length];
                BitConverter.GetBytes(code).CopyTo(frame, 0);
                BitConverter.GetBytes(body.Length).CopyTo(frame, 4);
                body.CopyTo(frame, 8);
                await _pipe!.WriteAsync(frame, token);

                byte[] header = await ReceiveAsync(8, token);
                int length = BitConverter.ToInt32(header, 4);

                if (BitConverter.ToInt32(header, 0) == 2 || length < 0 || length > 65536)
                    throw new IOException("Discord closed the connection.");

                byte[] reply = await ReceiveAsync(length, token);
                string text = Encoding.UTF8.GetString(reply);

                if (text.Contains("\"evt\":\"ERROR\""))
                    Note($"Discord rejected it: {text}");
            }

            private async Task<byte[]> ReceiveAsync(int count, CancellationToken token)
            {
                byte[] buffer = new byte[count];

                for (int read = 0; read < count;)
                {
                    int size = await _pipe!.ReadAsync(buffer.AsMemory(read), token);

                    if (size == 0)
                        throw new IOException("Discord closed the connection.");

                    read += size;
                }

                return buffer;
            }

            public void Dispose()
            {
                _pipe?.Dispose();
                _pipe = null;
            }
        }
    }
}

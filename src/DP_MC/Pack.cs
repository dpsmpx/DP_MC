using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DpMc;

public sealed record ModFile(string Name, string Url, string Sha256, long Size);
public sealed class Pack
{
    public const string MinecraftVersion = "1.12.2";
    public const string ForgeVersion = "14.23.5.2860";
    public const string ForgeUrl = "https://maven.minecraftforge.net/net/minecraftforge/forge/1.12.2-14.23.5.2860/forge-1.12.2-14.23.5.2860-installer.jar";
    public const string ProfileId = "dp_mc_cubeworld_1122";
    public static readonly ModFile[] Mods =
    [
        new("CubeGlider-1.12.2-1.0.0.jar", "https://github.com/dpsmpx/CubeGlider-1.12.2/releases/download/v1.0.0/CubeGlider-1.12.2-1.0.0.jar", "8c4a95e40edf31e291f6571c9258a11fcbc28cb802e31c20fc9789af3047f3c3", 33451),
        new("cubemove-1.0.0.jar", "https://github.com/dpsmpx/CubeGlider-1.12.2/releases/download/cubemove-v1.0.0/cubemove-1.0.0.jar", "79487937a7d71cba8691bb97ffab50311c432c8d16843c984ec3809bc8e4a0c2", 24569),
        new("Skillful-1.12.2-1.0.0.jar", "https://github.com/dpsmpx/CubeGlider-1.12.2/releases/download/skillful-v1.0.0/Skillful-1.12.2-1.0.0.jar", "db285109ff915d25970132d9785705f0b71b81903fbb0712c95181a35036b381", 38086),
        new("cwchar-1.0.0.jar", "https://github.com/dpsmpx/CubeGlider-1.12.2/releases/download/cwchar-v1.0.0/cwchar-1.0.0.jar", "d1177e2e09f089172ed0cd88143c594a1693f7ccacbf132f2422681ca1d0b967", 25895)
    ];

    public static string MinecraftDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
    public static string DataDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DP_MC");
    public static string GameDirectory => Path.Combine(DataDirectory, "instances", "CubeWorld-1.12.2");
    public static string ModsDirectory => Path.Combine(GameDirectory, "mods");
    public static string? FindForge(string directory)
    {
        string versions = Path.Combine(directory, "versions");
        if (!Directory.Exists(versions)) return null;
        foreach (string folder in Directory.EnumerateDirectories(versions))
        {
            string name = Path.GetFileName(folder);
            if (!name.Contains(ForgeVersion, StringComparison.Ordinal)) continue;
            try
            {
                var j = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, name + ".json")));
                if (j?["id"]?.GetValue<string>() != name ||
                    j?["inheritsFrom"]?.GetValue<string>() != MinecraftVersion ||
                    j?["mainClass"]?.GetValue<string>() != "net.minecraft.launchwrapper.Launch") continue;
                return name;
            }
            catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException) {}
        }
        return null;
    }

    public static async Task<bool> IsValidAsync(string file, ModFile mod, CancellationToken token)
    {
        if (!File.Exists(file) || new FileInfo(file).Length != mod.Size) return false;
        await using var stream = File.OpenRead(file);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, token))
            .Equals(mod.Sha256, StringComparison.OrdinalIgnoreCase);
    }

    public static async Task InstallModsAsync(HttpClient client, string directory, IProgress<string> progress, CancellationToken token)
    {
        Directory.CreateDirectory(directory);
        foreach (var mod in Mods)
        {
            token.ThrowIfCancellationRequested();
            string target = Path.Combine(directory, mod.Name);
            if (await IsValidAsync(target, mod, token)) { progress.Report(mod.Name + " — проверен"); continue; }
            string temp = target + "." + Guid.NewGuid().ToString("N") + ".part";
            try
            {
                progress.Report("Загрузка " + mod.Name);
                using var response = await client.GetAsync(mod.Url, HttpCompletionOption.ResponseHeadersRead, token);
                response.EnsureSuccessStatusCode();
                await using (var input = await response.Content.ReadAsStreamAsync(token))
                await using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    byte[] buffer = new byte[32768];
                    long total = 0;
                    int n;
                    while ((n = await input.ReadAsync(buffer, token)) > 0)
                    {
                        total += n;
                        if (total > mod.Size) throw new InvalidDataException("Слишком большой файл: " + mod.Name);
                        await output.WriteAsync(buffer.AsMemory(0, n), token);
                    }
                }
                if (!await IsValidAsync(temp, mod, token)) throw new InvalidDataException("SHA-256 не совпадает: " + mod.Name);
                using (var zip = ZipFile.OpenRead(temp))
                    if (zip.GetEntry("mcmod.info") is null) throw new InvalidDataException("Не является модом Forge: " + mod.Name);
                File.Move(temp, target, true);
                progress.Report(mod.Name + " — установлен");
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        // Never delete files belonging to other mods or user data.
        var expected = Mods.Select(m => m.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var extras = Directory.EnumerateFiles(directory, "*.jar").Where(f => !expected.Contains(Path.GetFileName(f))).ToArray();
        if (extras.Length != 0) progress.Report("Дополнительные JAR оставлены без изменений: " + string.Join(", ", extras.Select(Path.GetFileName)));
    }

    public static void WriteProfile(string file, string forgeId, string gameDir, string javaPath, int memoryMb)
    {
        if (memoryMb < 1024 || memoryMb > 16384) throw new ArgumentOutOfRangeException(nameof(memoryMb));
        if (string.IsNullOrWhiteSpace(forgeId)) throw new ArgumentException("Forge profile ID missing");
        var root = JsonNode.Parse(File.ReadAllText(file)) as JsonObject ?? throw new InvalidDataException("Некорректный JSON лаунчера");
        if (root["profiles"] is not JsonObject profiles) throw new InvalidDataException("Нет profiles в файле лаунчера");
        var profile = profiles[ProfileId] as JsonObject ?? new JsonObject();
        profile["name"] = "DP_MC · Cube World 1.12.2";
        profile["type"] = "custom";
        profile["lastVersionId"] = forgeId;
        profile["gameDir"] = gameDir;
        profile["javaDir"] = javaPath;
        profile["javaArgs"] = $"-Xms512M -Xmx{memoryMb}M -Dfile.encoding=UTF-8";
        profile["icon"] = "Grass";
        if (profiles[ProfileId] is null) profiles[ProfileId] = profile;
        // Never read or modify authentication/account records. Preserve all unrelated JSON.
        string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            File.Replace(temp, file, file + ".dp_mc.bak");
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public static async Task CheckJavaAsync(string path, CancellationToken token)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("Выберите java.exe из Java 8.", path);
        var psi = new ProcessStartInfo(path) { UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true, CreateNoWindow = true };
        psi.ArgumentList.Add("-version");
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Java не запустилась");
        try
        {
            var stderr = process.StandardError.ReadToEndAsync(token);
            var stdout = process.StandardOutput.ReadToEndAsync(token);
            await process.WaitForExitAsync(token);
            string result = await stderr + await stdout;
            if (process.ExitCode != 0 || !result.Contains("version \"1.8.", StringComparison.Ordinal))
                throw new InvalidOperationException("Для Minecraft 1.12.2 требуется Java 8. Выберите java.exe из JDK/JRE 8.");
        }
        catch (OperationCanceledException) { if (!process.HasExited) process.Kill(true); throw; }
    }

    public static async Task<string> DownloadForgeAsync(HttpClient client, CancellationToken token)
    {
        string cache = Path.Combine(DataDirectory, "cache");
        Directory.CreateDirectory(cache);
        string target = Path.Combine(cache, Path.GetFileName(ForgeUrl));
        string hash = (await client.GetStringAsync(ForgeUrl + ".sha1", token)).Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
        if (hash.Length != 40 || !hash.All(Uri.IsHexDigit)) throw new InvalidDataException("Неверная контрольная сумма Forge");
        async Task<bool> Valid(string file)
        {
            if (!File.Exists(file)) return false;
            await using var stream = File.OpenRead(file);
            return Convert.ToHexString(await SHA1.HashDataAsync(stream, token)).Equals(hash, StringComparison.OrdinalIgnoreCase);
        }
        if (await Valid(target)) return target;
        string temp = target + "." + Guid.NewGuid().ToString("N") + ".part";
        try
        {
            using var response = await client.GetAsync(ForgeUrl, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            await using (var input = await response.Content.ReadAsStreamAsync(token))
            await using (var output = File.Create(temp))
            {
                byte[] buffer = new byte[32768];
                long total = 0;
                int n;
                while ((n = await input.ReadAsync(buffer, token)) > 0)
                {
                    if ((total += n) > 40_000_000) throw new InvalidDataException("Installer too large");
                    await output.WriteAsync(buffer.AsMemory(0, n), token);
                }
            }
            if (!await Valid(temp)) throw new InvalidDataException("SHA-1 Forge не совпадает");
            File.Move(temp, target, true);
            return target;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}

using DpMc;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
static void Check(bool value, string name)
{
    if (!value) throw new Exception("FAIL: " + name);
    Console.WriteLine("PASS: " + name);
}
string temp = Path.Combine(Path.GetTempPath(), "dp_mc_test_" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temp);
try
{
    Check(Pack.Mods.Length == 4 && Pack.Mods.Select(m => m.Name).Distinct().Count() == 4, "four distinct mods");
    Check(Pack.Mods.All(m => m.Sha256.Length == 64 && m.Size > 0 && m.Url.StartsWith("https://github.com/dpsmpx/")), "pinned releases");
    string json = Path.Combine(temp, "launcher_profiles.json");
    File.WriteAllText(json, "{\"profiles\":{\"other\":{\"name\":\"Keep\"}},\"settings\":{\"a\":true}}");
    Pack.WriteProfile(json, "forge-test", temp, "java.exe", 4096);
    var root = JsonNode.Parse(File.ReadAllText(json))!;
    Check(root["profiles"]!["other"]!["name"]!.GetValue<string>() == "Keep", "preserve existing profile");
    Check(root["settings"]!["a"]!.GetValue<bool>(), "preserve settings");
    Check(root["profiles"]![Pack.ProfileId]!["lastVersionId"]!.GetValue<string>() == "forge-test", "new profile");
    Check(File.Exists(json + ".dp_mc.bak"), "backup");
    Pack.WriteProfile(json, "forge-test", temp, "java.exe", 2048);
    Check(JsonNode.Parse(File.ReadAllText(json))!["profiles"]![Pack.ProfileId]!["javaArgs"]!.GetValue<string>().Contains("-Xmx2048M"), "update own profile");
    var bytes = new byte[] { 1, 2, 3 };
    string file = Path.Combine(temp, "test.jar");
    File.WriteAllBytes(file, bytes);
    var mod = new ModFile("test.jar", "https://example.invalid", Convert.ToHexString(SHA256.HashData(bytes)), 3);
    Check(await Pack.IsValidAsync(file, mod, default), "valid hash");
    File.WriteAllBytes(file, new byte[] { 1, 2, 4 });
    Check(!await Pack.IsValidAsync(file, mod, default), "reject tampered file");
    Check(!await Pack.IsValidAsync(file, mod with { Size = 7 }, default), "reject size mismatch");
    string version = "1.12.2-forge-14.23.5.2860";
    string v = Path.Combine(temp, "versions", version);
    Directory.CreateDirectory(v);
    File.WriteAllText(Path.Combine(v, version + ".json"), "{\"id\":\"" + version + "\",\"inheritsFrom\":\"1.12.2\",\"mainClass\":\"net.minecraft.launchwrapper.Launch\"}");
    Check(Pack.FindForge(temp) == version, "find matching Forge");
    Console.WriteLine("All tests passed.");
}
finally { Directory.Delete(temp, true); }

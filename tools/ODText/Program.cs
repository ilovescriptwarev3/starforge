// ODText <paks> <out> : saves the plain-text files that ship with the game (scripts, level definitions, config)
using CUE4Parse.FileProvider; using CUE4Parse.UE4.Versions;
using var p = new DefaultFileProvider(args[0], SearchOption.AllDirectories, new VersionContainer(EGame.GAME_UE5_5), StringComparer.OrdinalIgnoreCase); p.Initialize(); p.Mount(); int n = 0, bad = 0;
foreach (var k in p.Files.Keys.Where(k => (k.StartsWith("A2/Content/LevelDefinitions", StringComparison.OrdinalIgnoreCase) || k.StartsWith("A2/Config", StringComparison.OrdinalIgnoreCase)) && !k.EndsWith(".uasset") && !k.EndsWith(".uexp") && !k.EndsWith(".umap")))
    try { var f = Path.Combine(args[1], k); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllBytes(f, p.SaveAsset(k)); n++; } catch { bad++; }
Console.WriteLine($"saved {n} failed {bad}");

// ODLm <paks> <usmap> <BuiltData path> <out> : saves every HQ light texture of one light file as raw DXT5
using CUE4Parse.FileProvider; using CUE4Parse.MappingsProvider.Usmap; using CUE4Parse.UE4.Versions; using CUE4Parse.UE4.Assets.Exports.Texture;
using var p = new DefaultFileProvider(args[0], SearchOption.AllDirectories, new VersionContainer(EGame.GAME_UE5_5), StringComparer.OrdinalIgnoreCase); p.Initialize(); p.Mount(); p.MappingsContainer = new FileUsmapTypeMappingsProvider(args[1]); int n = 0, k = 0;
foreach (var t in p.LoadPackage(args[2]).GetExports().OfType<UTexture2D>().Where(t => t.Name.StartsWith("HQ_"))) { var f = Path.Combine(args[3], args[2].Split('/')[^1] + "." + t.Name + ".dxt"); if (File.Exists(f)) { k++; continue; } var m = t.PlatformData.Mips.First(q => q.BulkData?.Data != null); if (m.SizeX != t.PlatformData.SizeX) Console.WriteLine($"{t.Name} only {m.SizeX}"); File.WriteAllBytes(f, m.BulkData.Data); n++; }
Console.WriteLine($"new {n} had {k}");

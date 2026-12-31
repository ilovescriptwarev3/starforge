// ODLight <paks> <usmap> <out> <listfile> [tex]   dumps exports to json; with "tex" follows material texture links and exports them (cubemaps too)
using CUE4Parse.FileProvider; using CUE4Parse.MappingsProvider.Usmap; using CUE4Parse.UE4.Versions; using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse_Conversion; using CUE4Parse_Conversion.Options; using Newtonsoft.Json; using Newtonsoft.Json.Linq;
using var p = new DefaultFileProvider(args[0], SearchOption.AllDirectories, new VersionContainer(EGame.GAME_UE5_5), StringComparer.OrdinalIgnoreCase);
CUE4Parse_Conversion.Textures.TextureDecoder.UseAssetRipperTextureDecoder = true;
p.Initialize(); p.Mount(); p.MappingsContainer = new FileUsmapTypeMappingsProvider(args[1]); Directory.CreateDirectory(args[2]);
bool tex = args.Length > 4; var s = new ExportSession { MaxDegreeOfParallelism = 4 }; var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
void Do(string m) {
    if (!seen.Add(m)) return;
    try {
        var ex = p.LoadPackage(m).GetExports().ToList(); var js = JsonConvert.SerializeObject(ex, Formatting.Indented);
        foreach (var e in ex) if (tex && e is UTexture t) { s.Add(t); Console.WriteLine($"TEX {e.ExportType} {e.Name} {t.Format} {t.PlatformData.SizeX}x{t.PlatformData.SizeY}"); }
        if (ex.All(e => e is UTexture)) return;
        File.WriteAllText(Path.Combine(args[2], Path.GetFileNameWithoutExtension(m) + ".json"), js);
        if (tex) foreach (var o in JArray.Parse(js).SelectTokens("$..ObjectPath").Select(x => x.ToString()).Distinct())
            if (o.StartsWith("/Game") || o.StartsWith("/Engine/")) { var n = o.Split('/')[^1]; if (n.StartsWith("T") || n.StartsWith("MI_") || n.StartsWith("MM_")) Do(o[..o.LastIndexOf('.')]); }
    } catch (Exception e) { Console.WriteLine("FAIL " + m + " " + e.Message.Split('\n')[0]); }
}
foreach (var m in File.ReadAllLines(args[3]).Where(x => x.Trim() != "")) Do(m);
if (tex) { var err = new List<string>();
    await s.RunAsync(args[2], new ExportOptions(textureFormat: ETextureFormat.Png, exportMaterials: false), new Progress<ExportProgress>(x => { if (x.LastResult is { Success: false } b) Console.WriteLine("ERR " + b.ObjectPath + " " + b.Error?.Message); }), CancellationToken.None); }

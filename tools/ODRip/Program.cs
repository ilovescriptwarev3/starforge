// ODRip <paks> <out> <usmap> <listfile>   exports meshes, the textures their materials use, and materials.json
using CUE4Parse.FileProvider;
using CUE4Parse.MappingsProvider.Usmap;
using CUE4Parse.UE4.Assets.Exports;
using CUE4Parse.UE4.Assets.Exports.StaticMesh;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Versions;
using CUE4Parse_Conversion;
using CUE4Parse_Conversion.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

var (paks, outDir, usmap, list) = (args[0], args[1], args[2], args[3]);
using var p = new DefaultFileProvider(paks, SearchOption.AllDirectories, new VersionContainer(Environment.GetEnvironmentVariable("UE") == "4" ? EGame.GAME_UE5_4 : EGame.GAME_UE5_5), StringComparer.OrdinalIgnoreCase);
p.ReadNaniteData = Environment.GetEnvironmentVariable("NONANITE") == null;
CUE4Parse_Conversion.Textures.TextureDecoder.UseAssetRipperTextureDecoder = true;
p.Initialize(); p.Mount();
p.MappingsContainer = new FileUsmapTypeMappingsProvider(usmap);
Directory.CreateDirectory(outDir);
var session = new ExportSession { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount / 2) };
var mats = new JObject(); var meshes = new JObject(); var textures = new JObject(); var fails = new List<string>();

string PathOf(JToken t) => t?["ObjectPath"]?.ToString();
UObject LoadPath(string path) {
    if (string.IsNullOrEmpty(path)) return null;
    try { return p.LoadPackage(path.Contains('.') ? path[..path.LastIndexOf('.')] : path).GetExports().FirstOrDefault(); }
    catch (Exception e) { fails.Add(path + " :: " + e.Message); return null; }
}
void AddTexture(string path) {
    if (path == null || textures.ContainsKey(path)) return;
    var o = LoadPath(path);
    textures[path] = o?.ExportType ?? "MISSING";
    if (o is UTexture2D t) { textures[path] = t.GetPathName(); try { session.Add(t); } catch (Exception e) { fails.Add(path + " :: " + e.Message); } }
}
// Raw properties of a material and all its parents, so nothing depends on parameter-name guessing.
void AddMaterial(string path) {
    if (path == null || mats.ContainsKey(path)) return;
    var o = LoadPath(path);
    if (o == null) { mats[path] = null; return; }
    var j = JObject.Parse(JsonConvert.SerializeObject(o));
    mats[path] = j;
    foreach (var t in j.SelectTokens("$..ObjectName").ToList())
        if (t.ToString().StartsWith("Texture")) AddTexture(t.Parent.Parent["ObjectPath"]?.ToString());
    AddMaterial(PathOf(j.SelectToken("Properties.Parent")));
}
foreach (var m in File.ReadAllLines(list).Where(x => x.Trim() != "")) {
    try {
        var exs = p.LoadPackage(m).GetExports().ToList(); bool multi = args.Length > 4;
        foreach (var e in exs) {
            if (e is not UStaticMesh sm) continue;
            session.Add(sm);
            var j = JObject.Parse(JsonConvert.SerializeObject(sm));
            var slots = new JArray();
            foreach (var s in j.SelectTokens("Properties.StaticMaterials[*]")) {
                var mp = PathOf(s["MaterialInterface"]); AddMaterial(mp);
                slots.Add(new JObject { ["slot"] = s["MaterialSlotName"], ["material"] = mp });
            }
            if (slots.Count == 0) fails.Add(m + " :: no StaticMaterials; props=" + string.Join(",", (j["Properties"] as JObject)?.Properties().Select(x => x.Name) ?? []));
            meshes[multi ? sm.GetPathName() : m] = slots;
        }
    } catch (Exception e) { fails.Add(m + " :: " + e.GetType().Name + " " + e.Message); }
}
if (args.Length > 4) foreach (var x in File.ReadAllLines(args[4])) if (x.Trim() != "") { var i = x.LastIndexOf('.'); AddMaterial(x[..i] + ".0"); }   // materials that levels put on pieces
var opt = new ExportOptions(meshFormat: EMeshFormat.Gltf2, naniteMeshFormat: ENaniteMeshFormat.NaniteFirst, textureFormat: ETextureFormat.Png, exportMaterials: false, exportMorphTargets: false, socketFormat: ESocketFormat.Bone, pngCompressionLevel: 3);
var prog = new Progress<ExportProgress>(x => { if (x.LastResult is { Success: false } b) lock (fails) fails.Add(b.ObjectPath + " :: " + b.Error?.Message); });
await session.RunAsync(outDir, opt, prog, CancellationToken.None);
File.WriteAllText(Path.Combine(outDir, "materials.json"), new JObject { ["meshes"] = meshes, ["materials"] = mats, ["textures"] = textures }.ToString());
File.WriteAllLines(Path.Combine(outDir, "failures.txt"), fails);
Console.WriteLine($"meshes {meshes.Count} materials {mats.Count} textures {textures.Count} failures {fails.Count}");

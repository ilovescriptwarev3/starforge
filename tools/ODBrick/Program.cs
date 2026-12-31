using CUE4Parse.FileProvider; using CUE4Parse.UE4.Versions; using CUE4Parse.MappingsProvider.Usmap; using Newtonsoft.Json; using System.Reflection; using System.Collections;
// ODBrick <paks> <usmap> <list.txt> <outdir> : where each area's detailed light goes in the big light grid -> <file>.<n>.bricks.json (same numbering as ODVlm)
var p = new DefaultFileProvider(args[0], SearchOption.AllDirectories, new VersionContainer(EGame.GAME_UE5_5), StringComparer.OrdinalIgnoreCase); p.Initialize(); p.Mount(); p.MappingsContainer = new FileUsmapTypeMappingsProvider(args[1]); const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance; bool told = false;
object G(object o, string n) => o?.GetType().GetField(n, F)?.GetValue(o) ?? o?.GetType().GetProperty(n, F)?.GetValue(o);
foreach (var f in File.ReadAllLines(args[2]).Where(x => x.Trim() != "")) foreach (var e in p.LoadPackage(f.Trim()).GetExports()) if (e.ExportType.Contains("MapBuildData") && G(e, "LevelPrecomputedVolumetricLightmapBuildData") is IDictionary d)
{
    int k = 0, all = 0; foreach (DictionaryEntry q in d)
    {
        if (q.Value == null) continue; var v = q.Value; if (!told) { told = true; Console.WriteLine(string.Join(", ", v.GetType().GetMembers(F).Where(m => m is FieldInfo or PropertyInfo).Select(m => m.Name + ":" + (m is FieldInfo a ? a.FieldType.Name : ((PropertyInfo)m).PropertyType.Name)))); }
        var o = new Dictionary<string, object> { ["key"] = q.Key?.ToString() }; foreach (var n in new[] { "SubLevelBrickPositions", "IndirectionTextureOriginalValues" }) if (G(v, n) is IEnumerable a) { o[n] = a.Cast<object>().Select(x => JsonConvert.SerializeObject(x)).ToArray(); all += ((string[])o[n]).Length; }
        File.WriteAllText(Path.Combine(args[3], Path.GetFileNameWithoutExtension(f.Trim()) + "." + k++ + ".bricks.json"), JsonConvert.SerializeObject(o));
    }
    Console.WriteLine($"{Path.GetFileNameWithoutExtension(f.Trim())}: {k} pieces, {all} entries");
}

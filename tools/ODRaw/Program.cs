// ODRaw <paks> <material list> <out.json> [dump] : static switch values stored in each cooked material
using CUE4Parse.FileProvider; using CUE4Parse.UE4.Versions; using CUE4Parse.UE4.Assets; using Newtonsoft.Json.Linq;
using var p = new DefaultFileProvider(args[0], SearchOption.AllDirectories, new VersionContainer(EGame.GAME_UE5_5), StringComparer.OrdinalIgnoreCase); p.Initialize(); p.Mount(); p.MappingsContainer = new CUE4Parse.MappingsProvider.Usmap.FileUsmapTypeMappingsProvider(args[3]); var o = new JObject(); int bad = 0;
foreach (var m in File.ReadAllLines(args[1]).Where(x => x.Trim() != "")) try {
    var path = m[..m.LastIndexOf('.')]; var pk = p.LoadPackage(path); var names = pk.NameMap.Select(n => n.Name).ToArray(); var b = p.SaveAsset(p.Files.Keys.First(k => k.EndsWith(path[6..] + ".uasset", StringComparison.OrdinalIgnoreCase))); var j = new JObject();
    for (int i = 0; i < names.Length; i++) { if (names[i] == null || !(names[i].StartsWith("Use ") || names[i].StartsWith("Enable") || names[i].StartsWith("Is ") || names[i].StartsWith("Invert"))) continue; for (int k = 8; k + 32 <= b.Length; k++) if (BitConverter.ToInt32(b, k) == i && BitConverter.ToInt32(b, k + 4) == 0 && b[k + 8] == 2 && BitConverter.ToInt32(b, k + 9) == -1 && b[k - 4] == 9 && b[k - 3] == 1 && b[k - 2] == 0 && b[k - 1] == 7 && (b[k - 5] & 0x7f) == 0) { j[names[i]] = (b[k - 5] & 0x80) == 0; break; } }
    o[m] = j; } catch (Exception e) { if (bad++ == 0) Console.WriteLine(m + " " + e.Message); }
File.WriteAllText(args[2], o.ToString()); Console.WriteLine($"{o.Count} ok {bad} bad");

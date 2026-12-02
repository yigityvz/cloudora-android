using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Cloudora.Puzzle;
using Cloudora.Sandbox;
using UnityEditor;
using UnityEngine;

namespace Cloudora.Editor.Sandbox
{
    // Cloudora_v4.5.0_Sunum.html içindeki bölüm üreticisinin (CL.generate) aktarımı.
    // Tek fark: renk havuzu 0-5 (Güneş..Şimşek). HTML'deki Buz rengi oyunda yok; Gökkuşağı ana oyunda joker olduğu için kullanılmaz.
    // Yalnızca Editor'de çalışır; çıktı Scripts/Sandbox/SandboxLevelData.Generated.cs dosyasıdır. Elle düzenleme yapılmaz.
    public static partial class SandboxLevelGenerator
    {
        public const string OutputPath = "Assets/_Cloudora/Scripts/Sandbox/SandboxLevelData.Generated.cs";
        public static readonly int[] Difficulties = { 0, 0, 1, 2, 2 };
        private static readonly int[] ColorCount = { 3, 4, 5 };
        private static readonly HashSet<string> TubeMechanics = new() { "dark", "frost", "tornado", "drizzle", "mirror", "mill" };

        private sealed class Rng
        {
            private uint _s;
            public Rng(int seed) { _s = unchecked((uint)((ulong)seed * 2654435761UL + 12345UL)); if (_s == 0) _s = 1; }
            public double Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return _s / 4294967296.0; }
            public int Below(int n) => (int)(Next() * n);
        }

        private static List<T> Shuffle<T>(List<T> a, Rng r)
        {
            for (int i = a.Count - 1; i > 0; i--) { int j = r.Below(i + 1); (a[i], a[j]) = (a[j], a[i]); }
            return a;
        }

        public static SandboxLevel Generate(string mech, int diff, int seed, int limit = 250000)
        {
            var r = new Rng(seed);
            int colors = ColorCount[diff];
            for (int attempt = 0; attempt < 300; attempt++)
            {
                var types = Shuffle(Enumerable.Range(0, 6).Select(x => (WeatherType)x).ToList(), r).Take(colors).ToList();
                var karmaSet = mech == "karma" ? Shuffle(new List<string> { "dark", "frost", "tornado", "links" }, r).Take(diff < 2 ? 2 : 3).ToList() : new List<string>();
                if (mech == "steam" || (mech == "karma" && diff != 1)) types[0] = WeatherType.Steam;
                if (mech == "sand") types[0] = WeatherType.Sand;
                var pool = Shuffle(types.SelectMany(t => new[] { t, t, t, t }).ToList(), r);
                if (mech == "prism")
                {
                    int k = diff == 0 ? 1 : 2; var used = new HashSet<WeatherType>();
                    for (int i = 0; i < pool.Count && used.Count < k; i++) if (used.Add(pool[i])) pool[i] = WeatherType.Prism;
                }
                var tubes = new List<List<WeatherType>>();
                for (int t = 0; t < colors; t++) tubes.Add(pool.GetRange(t * SandboxRules.Capacity, SandboxRules.Capacity));
                // Prizma hep tüpün en üstünde başlar: ilk dokunuşu oyuncunun dökümü olsun (Efe'nin kararı, 2026-11-28).
                if (mech == "prism") foreach (var t in tubes) { var rest = t.Where(x => x != WeatherType.Prism).ToList(); int k = t.Count - rest.Count; t.Clear(); t.AddRange(rest); for (int i = 0; i < k; i++) t.Add(WeatherType.Prism); }
                tubes.Add(new List<WeatherType>()); tubes.Add(new List<WeatherType>());

                var p = new SandboxProps();
                var lists = new Dictionary<string, List<int>>();
                var free = Shuffle(Enumerable.Range(0, colors).ToList(), r);
                int Take() { if (free.Count == 0) return -1; int x = free[0]; free.RemoveAt(0); return x; }
                void AddTube(string name) { int x = Take(); if (x < 0) return; if (!lists.TryGetValue(name, out var l)) lists[name] = l = new List<int>(); l.Add(x); }
                int many = diff < 2 ? 1 : 2;

                if (mech == "well" || mech == "thin") lists[mech] = new List<int> { colors + 1 };
                if (TubeMechanics.Contains(mech)) for (int i = 0; i < many; i++) AddTube(mech);
                var links = new List<int>();
                if (mech == "links" || karmaSet.Contains("links"))
                {
                    int pairs = mech == "links" && diff == 2 && colors >= 4 ? 2 : 1;
                    for (int i = 0; i < pairs; i++) { int a = Take(), b = Take(); if (a >= 0 && b >= 0) { links.Add(a); links.Add(b); } }
                }
                foreach (var m in karmaSet) if (m != "links") AddTube(m);
                var seal = new List<int[]>();
                if (mech == "seal")
                {
                    for (int i = 0; i < (diff == 2 ? 2 : 1); i++)
                    {
                        int ti = Take(); var opts = types.Where(c => !tubes[ti].Contains(c)).ToList();
                        if (opts.Count == 0) break;
                        seal.Add(new[] { ti, (int)opts[r.Below(opts.Count)] });
                    }
                    if (seal.Count == 0) continue;
                }
                var drip = new List<int[]>();
                if (mech == "drip")
                {
                    p.Every = 3;
                    for (int i = 0; i < many; i++)
                    {
                        int ti = Take(), tg;
                        do { tg = r.Below(tubes.Count); } while (tg == ti || drip.Any(d => d[0] == tg));
                        drip.Add(new[] { ti, tg });
                    }
                }
                int stormTube = -1;
                if (mech == "storm") { stormTube = Take(); p.Storm = new[] { new[] { stormTube, 999 } }; }

                int[] L(string k) => lists.TryGetValue(k, out var l) ? l.ToArray() : null;
                p.Dark = L("dark"); p.Frost = L("frost"); p.Tornado = L("tornado"); p.Drizzle = L("drizzle");
                p.Mirror = L("mirror"); p.Mill = L("mill"); p.Well = L("well"); p.Thin = L("thin");
                p.Links = links.Count > 0 ? links.ToArray() : null;
                p.Seal = seal.Count > 0 ? seal.ToArray() : null;
                p.Drip = drip.Count > 0 ? drip.ToArray() : null;

                var level = new SandboxLevel { Tubes = tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())).ToArray(), Props = p };
                var st = SandboxRules.Create(level);
                level.Tubes = st.Tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())).ToArray(); // gerçek dizilimle yaz
                if (Enumerable.Range(0, st.Config.N).Any(i => SandboxRules.Complete(st, i))) continue;
                var sol = SandboxRules.Solve(st, limit);
                if (sol == null || sol.Count < colors * 2) continue;

                // Mekanik gerçekten devrede mi?
                var special = SpecialTubes(p);
                var sim = st.Clone(); bool touched = false, dripped = false; int stormAt = -1;
                for (int idx = 0; idx < sol.Count; idx++)
                {
                    var (a, b) = sol[idx];
                    if (special.Contains(a) || special.Contains(b)) touched = true;
                    var res = SandboxRules.Move(sim, a, b);
                    if (res.Dripped.Count > 0) dripped = true;
                    if (stormAt < 0 && stormTube >= 0 && SandboxRules.Complete(sim, stormTube)) stormAt = idx + 1;
                }
                if (special.Count > 0 && !touched) continue;
                if (mech == "drip" && !dripped) continue;
                if (mech == "storm")
                {
                    if (stormAt < 3) continue;
                    p.Storm = new[] { new[] { stormTube, stormAt + 2 } };
                    sol = SandboxRules.Solve(SandboxRules.Create(level), limit);
                    if (sol == null) continue;
                }
                level.Solution = sol.Count;
                level.Seed = seed;
                return level;
            }
            return null;
        }

        public static HashSet<int> SpecialTubes(SandboxProps p)
        {
            var s = new HashSet<int>();
            foreach (var a in new[] { p.Dark, p.Frost, p.Tornado, p.Drizzle, p.Mirror, p.Mill, p.Links, p.Well, p.Thin, p.Pipes, p.Echo, p.Thermo })
                if (a != null) foreach (int i in a) s.Add(i);
            return s;
        }

        // Bir bölge için 5 bölüm: Difficulties sırasıyla, tohum 1'den başlayıp ilk geçerli ve farklı bölüm alınır.
        public static List<SandboxLevel> Region(string mech, int regionIndex)
        {
            var result = new List<(int diff, SandboxLevel level)>();
            var seen = new HashSet<string>();
            int seed = regionIndex * 1000;
            foreach (int diff in Difficulties)
            {
                SandboxLevel level = null;
                while (level == null)
                {
                    seed++;
                    var candidate = Generate(mech, diff, seed);
                    if (candidate != null && seen.Add(string.Join("/", candidate.Tubes) + Describe(candidate.Props))) level = candidate;
                    if (seed > regionIndex * 1000 + 900) throw new InvalidOperationException($"{mech} zorluk {diff}: bölüm bulunamadı");
                }
                result.Add((diff, level));
            }
            return result.OrderBy(x => x.diff).ThenBy(x => x.level.Solution).Select(x => x.level).ToList();
        }

        private static string Describe(SandboxProps p) => SandboxCodeWriter.Props(p);

        [MenuItem("Cloudora/Test Alanı/Bölümleri Üret")]
        public static void GenerateFromMenu() => Write();

        // Batch: Unity.exe -batchmode -quit -projectPath <proje> -executeMethod Cloudora.Editor.Sandbox.SandboxLevelGenerator.RunBatch
        public static void RunBatch()
        {
            try { Write(); Debug.Log("CLOUDORA_SANDBOX_LEVELS PASS"); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("CLOUDORA_SANDBOX_LEVELS FAIL " + e); EditorApplication.Exit(1); }
        }

        public static void Write()
        {
            var sb = new StringBuilder();
            sb.Append("// <auto-generated>\r\n// Cloudora.Editor.Sandbox.SandboxLevelGenerator tarafından üretildi. Elle düzenlemeyin.\r\n// </auto-generated>\r\n");
            sb.Append("namespace Cloudora.Sandbox\r\n{\r\n    public static partial class SandboxCatalog\r\n    {\r\n        private static readonly SandboxLevel[][] GeneratedLevels =\r\n        {\r\n");
            for (int region = 0; region < SandboxCatalog.BaseRegionCount; region++)
            {
                string id = SandboxCatalog.RegionIds[region];
                var levels = Region(id, region + 1);
                sb.Append($"            new[] // {region + 1}. {id}\r\n            {{\r\n");
                foreach (var level in levels)
                {
                    sb.Append("                new SandboxLevel { Tubes = new[] { ")
                      .Append(string.Join(", ", level.Tubes.Select(t => "\"" + t + "\"")))
                      .Append(" }, Props = ").Append(SandboxCodeWriter.Props(level.Props))
                      .Append($", Solution = {level.Solution}, Seed = {level.Seed} }},\r\n");
                }
                sb.Append("            },\r\n");
                Debug.Log($"CLOUDORA_SANDBOX_REGION {region + 1} {id}: " + string.Join(", ", levels.Select(l => l.Solution)));
            }
            sb.Append("        };\r\n    }\r\n}\r\n");
            File.WriteAllText(OutputPath, sb.ToString(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(OutputPath);
        }
    }

    public static class SandboxCodeWriter
    {
        public static string Props(SandboxProps p)
        {
            var parts = new List<string>();
            void Ints(string name, int[] a) { if (a != null && a.Length > 0) parts.Add($"{name} = new[] {{ {string.Join(", ", a)} }}"); }
            void Pairs(string name, int[][] a) { if (a != null && a.Length > 0) parts.Add($"{name} = new[] {{ {string.Join(", ", a.Select(x => $"new[] {{ {x[0]}, {x[1]} }}"))} }}"); }
            Ints("Dark", p.Dark); Ints("Frost", p.Frost); Ints("Tornado", p.Tornado); Ints("Drizzle", p.Drizzle);
            Ints("Well", p.Well); Ints("Thin", p.Thin); Ints("Mirror", p.Mirror); Ints("Mill", p.Mill); Ints("Links", p.Links);
            Pairs("Seal", p.Seal); Pairs("Storm", p.Storm); Pairs("Drip", p.Drip);
            if (p.Drip != null && p.Drip.Length > 0) parts.Add($"Every = {p.Every}");
            Ints("Pipes", p.Pipes); Ints("Echo", p.Echo); Ints("Thermo", p.Thermo); Pairs("Breath", p.Breath);
            if (p.RainbowBirth) parts.Add("RainbowBirth = true");
            if (p.LightningChain) parts.Add("LightningChain = true");
            if (p.JetEvery > 0) parts.Add($"JetEvery = {p.JetEvery}");
            if (p.Tilts > 0) parts.Add($"Tilts = {p.Tilts}");
            if (p.DayEvery > 0) parts.Add($"DayEvery = {p.DayEvery}");
            if (!string.IsNullOrEmpty(p.Seasons)) parts.Add($"Seasons = \"{p.Seasons}\"");
            if (p.Reaction) parts.Add("Reaction = true");
            if (!string.IsNullOrEmpty(p.Queue)) parts.Add($"Queue = \"{p.Queue}\", QueueEvery = {p.QueueEvery}");
            if (p.Orders != null && p.Orders.Length > 0) parts.Add($"Basket = {p.Basket}, Orders = new[] {{ {string.Join(", ", p.Orders.Select(o => "\"" + o + "\""))} }}");
            if (p.Players > 0) parts.Add($"Players = {p.Players}");
            return parts.Count == 0 ? "new SandboxProps()" : "new SandboxProps { " + string.Join(", ", parts) + " }";
        }
    }
}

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
    // Test Alanı bölge 17 ve sonrası (Efe'nin 2026-11-28 listesi). İlk 16 bölgenin verisine dokunmaz:
    // çıktı ayrı dosyadır (SandboxLevelDataExtra.Generated.cs). Her bölüm çözücüyle doğrulanır ve
    // mekanik kapatılınca aynı çözüm bozulmalıdır (yoksa bölüm alınmaz).
    public static partial class SandboxLevelGenerator
    {
        public const string ExtraOutputPath = "Assets/_Cloudora/Scripts/Sandbox/SandboxLevelDataExtra.Generated.cs";

        public static SandboxLevel GenerateExtra(string mech, int diff, int seed, int limit = 250000)
        {
            var r = new Rng(seed);
            int colors = ColorCount[diff];
            if (mech == "reaction") return GenerateReactionBackward(diff, seed, r, limit);
            if (mech == "thermo" || mech == "rainbow" || mech == "lightning" || mech == "breath") return GenerateBatch2(mech, diff, seed, r, limit);
            if (mech == "jet" || mech == "tilt" || mech == "solstice" || mech == "seasons") return GenerateBatch3(mech, diff, seed, r, limit);
            if (mech == "orders") return GenerateOrders(diff, seed, r, limit);
            if (mech == SandboxCatalog.CoopId) return GenerateCoop(diff, seed, r, limit);
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var types = Shuffle(Enumerable.Range(0, 6).Select(x => (WeatherType)x).ToList(), r).Take(colors).ToList();

                var pool = Shuffle(types.SelectMany(t => new[] { t, t, t, t }).ToList(), r);
                var p = new SandboxProps();
                var queue = new List<WeatherType>();
                if (mech == "bulletin")
                {
                    int k = diff == 0 ? 2 : diff == 1 ? 3 : 4;
                    for (int i = 0; i < k; i++) { int at = r.Below(pool.Count); queue.Add(pool[at]); pool.RemoveAt(at); }
                    p.Queue = new string(queue.Select(SandboxRules.ToCode).ToArray()); p.QueueEvery = 3;
                }
                var tubes = new List<List<WeatherType>>();
                for (int t = 0; t * SandboxRules.Capacity < pool.Count; t++) tubes.Add(pool.Skip(t * SandboxRules.Capacity).Take(SandboxRules.Capacity).ToList());
                int full = tubes.Count(t => t.Count == SandboxRules.Capacity);
                tubes.Add(new List<WeatherType>()); tubes.Add(new List<WeatherType>());
                int many = diff < 2 ? 1 : 2;

                if (mech == "pipes")
                {
                    var starts = Shuffle(Enumerable.Range(0, full - 1).ToList(), r);
                    var used = new HashSet<int>(); var pipes = new List<int>();
                    foreach (int i in starts) { if (pipes.Count / 2 >= many) break; if (used.Contains(i) || used.Contains(i + 1)) continue; used.Add(i); used.Add(i + 1); pipes.Add(i); pipes.Add(i + 1); }
                    p.Pipes = pipes.ToArray();
                }
                if (mech == "echo") p.Echo = Shuffle(Enumerable.Range(0, full).ToList(), r).Take(many).OrderBy(x => x).ToArray();

                var level = new SandboxLevel { Tubes = tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())).ToArray(), Props = p };
                var st = SandboxRules.Create(level);
                level.Tubes = st.Tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())).ToArray();
                if (Enumerable.Range(0, st.Config.N).Any(i => SandboxRules.Complete(st, i))) continue;
                if (!Stable(st)) continue;
                var sol = SandboxRules.Solve(st, limit);
                if (sol == null || sol.Count < colors * 2) continue;
                if (!MechanicMatters(level, mech, sol)) continue;
                level.Solution = sol.Count;
                level.Seed = seed;
                return level;
            }
            return null;
        }

        private static List<WeatherType> ReactionTypes(int diff, Rng r)
        {
            int colors = ColorCount[diff];
            var types = new List<WeatherType> { WeatherType.Sun, WeatherType.Rain, WeatherType.Snow };
            if (diff >= 2) types.Add(WeatherType.Moon);
            var extra = Shuffle(new List<WeatherType> { WeatherType.Wind, WeatherType.Lightning, WeatherType.Moon }.Where(x => !types.Contains(x)).ToList(), r);
            while (types.Count < colors) { types.Add(extra[0]); extra.RemoveAt(0); }
            return types;
        }

        // Erime Tepkimesi: renk sayısı değiştiği için çözülmüş tahtadan geriye doğru üretilir (Efe'nin talimatı).
        // Her ters hamle, ileri yönde yasal bir dökümün tersidir; ters tepkime: güneşin üstündeki yağmur grubu kar olarak,
        // ayın üstündeki kar grubu yağmur olarak geri alınır. Böylece bölüm yapı gereği çözülebilir; çözücü en kısa yolu ölçer.
        private static SandboxLevel GenerateReactionBackward(int diff, int seed, Rng r, int limit)
        {
            int colors = ColorCount[diff], need = diff == 0 ? 1 : 2, steps = 18 + diff * 10;
            for (int attempt = 0; attempt < 200; attempt++)
            {
                var types = ReactionTypes(diff, r);
                var tubes = types.Select(x => Enumerable.Repeat(x, SandboxRules.Capacity).ToList()).ToList();
                tubes.Add(new List<WeatherType>()); tubes.Add(new List<WeatherType>());
                int reactions = 0, done = 0;
                for (int k = 0; k < steps * 8 && done < steps; k++)
                {
                    int y = r.Below(tubes.Count); var Y = tubes[y];
                    if (Y.Count == 0) continue;
                    var c = Y[Y.Count - 1]; int g = SandboxRules.TopGroup(Y), n = 1 + r.Below(g);
                    WeatherType? below = Y.Count - n - 1 >= 0 ? Y[Y.Count - n - 1] : null;
                    bool inverse = below.HasValue && ((c == WeatherType.Rain && below == WeatherType.Sun) || (c == WeatherType.Snow && below == WeatherType.Moon));
                    bool react = inverse && reactions < need * 2 && r.Next() < .6;
                    var w = react ? (c == WeatherType.Rain ? WeatherType.Snow : WeatherType.Rain) : c;
                    if (!react && below.HasValue && below.Value != c) continue; // ileri döküm normal uyum ister
                    var targets = Enumerable.Range(0, tubes.Count).Where(x => x != y && tubes[x].Count + n <= SandboxRules.Capacity && (tubes[x].Count == 0 || tubes[x][tubes[x].Count - 1] != w)).ToList();
                    if (targets.Count == 0) continue;
                    var X = tubes[targets[r.Below(targets.Count)]];
                    Y.RemoveRange(Y.Count - n, n);
                    for (int i = 0; i < n; i++) X.Add(w);
                    if (react) reactions++;
                    done++;
                }
                if (reactions < need) continue;
                tubes = Shuffle(tubes, r);
                var level = new SandboxLevel { Tubes = tubes.Select(x => new string(x.Select(SandboxRules.ToCode).ToArray())).ToArray(), Props = new SandboxProps { Reaction = true } };
                var st = SandboxRules.Create(level);
                if (Enumerable.Range(0, st.Config.N).Any(i => SandboxRules.Complete(st, i))) continue;
                var sol = SandboxRules.Solve(st, limit);
                if (sol == null || sol.Count < colors * 2) continue;
                if (!MechanicMatters(level, "reaction", sol)) continue;
                level.Solution = sol.Count; level.Seed = seed;
                return level;
            }
            return null;
        }

        // Bölge 21-24: rastgele tahta + mekanik + çözücü doğrulaması (mekanik kapatılınca çözüm bozulmalı).
        private static SandboxLevel GenerateBatch2(string mech, int diff, int seed, Rng r, int limit)
        {
            int colors = ColorCount[diff], many = diff < 2 ? 1 : 2;
            // Nefes alan tüpe her renk konabildiği için 5 renkte durum sayısı patlıyor: en çok 4 renk; zorluk 2 nefes alan tüpten gelir.
            if (mech == "breath") colors = Math.Min(colors, 4);
            for (int attempt = 0; attempt < 300; attempt++)
            {
                var must = mech switch
                {
                    "thermo" => new List<WeatherType> { WeatherType.Sun, WeatherType.Rain, WeatherType.Snow },
                    "rainbow" => new List<WeatherType> { WeatherType.Sun, WeatherType.Rain },
                    "lightning" => new List<WeatherType> { WeatherType.Lightning },
                    _ => new List<WeatherType>()
                };
                var rest = Shuffle(Enumerable.Range(0, 6).Select(x => (WeatherType)x).Where(x => !must.Contains(x)).ToList(), r);
                var types = must.Concat(rest).Take(colors).ToList();
                var pool = Shuffle(types.SelectMany(t => new[] { t, t, t, t }).ToList(), r);
                var p = new SandboxProps();
                if (mech == "thermo")
                {
                    // Bazı yağmurlar kar olarak başlar: termometrede eritilmeleri gerekir.
                    var rains = Enumerable.Range(0, pool.Count).Where(i => pool[i] == WeatherType.Rain).ToList();
                    foreach (int i in Shuffle(rains, r).Take(diff == 0 ? 1 : 2)) pool[i] = WeatherType.Snow;
                }
                if (mech == "rainbow")
                {
                    // Bir renkten bir hava eksik, yerine tek başına bir "yabancı" hava: gökkuşağı olunca o rengi tamamlar.
                    var x = types[types.Count - 1];
                    var stray = Enumerable.Range(0, 6).Select(k => (WeatherType)k).First(k => !types.Contains(k));
                    var at = Enumerable.Range(0, pool.Count).Where(i => pool[i] == x).ToList();
                    pool[at[r.Below(at.Count)]] = stray;
                }
                var tubes = new List<List<WeatherType>>();
                for (int t = 0; t < colors; t++) tubes.Add(pool.Skip(t * SandboxRules.Capacity).Take(SandboxRules.Capacity).ToList());
                tubes.Add(new List<WeatherType>()); tubes.Add(new List<WeatherType>());
                var full = Shuffle(Enumerable.Range(0, colors).ToList(), r);
                if (mech == "thermo") p.Thermo = full.Take(many).OrderBy(x => x).ToArray();
                if (mech == "rainbow") p.RainbowBirth = true;
                if (mech == "lightning")
                {
                    p.LightningChain = true;
                    var kinds = Shuffle(new List<string> { "seal", "dark", "frost" }, r).Take(many).ToList();
                    var spots = Shuffle(Enumerable.Range(0, tubes.Count).ToList(), r);
                    int s0 = 0;
                    foreach (var kind in kinds)
                    {
                        int tube = spots[s0++];
                        if (kind == "seal") { var opts = types.Where(c => !tubes[tube].Contains(c)).ToList(); if (opts.Count == 0) continue; p.Seal = new[] { new[] { tube, (int)opts[r.Below(opts.Count)] } }; }
                        if (kind == "dark") p.Dark = new[] { tube };
                        if (kind == "frost") p.Frost = new[] { tube };
                    }
                    if (p.Seal == null && p.Dark == null && p.Frost == null) continue;
                }
                if (mech == "breath")
                {
                    // Boş tüplerden biri nefes alır; küçük başlar.
                    p.Breath = many == 1 ? new[] { new[] { colors + r.Below(2), 2 + r.Below(2) } } : new[] { new[] { colors, 2 + r.Below(2) }, new[] { colors + 1, 2 + r.Below(2) } };
                }
                var level = new SandboxLevel { Tubes = tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())).ToArray(), Props = p };
                var st = SandboxRules.Create(level);
                if (Enumerable.Range(0, st.Config.N).Any(i => SandboxRules.Complete(st, i))) continue;
                if (mech == "thermo" && p.Thermo.Any(i => System.Math.Abs(SandboxRules.Temperature(st, i)) >= 2)) continue; // başlangıçta dönüşüm beklemesin
                var sol = SandboxRules.Solve(st, limit);
                if (sol == null || sol.Count < colors * 2) continue;
                if (!MechanicMatters(level, mech, sol)) continue;
                level.Solution = sol.Count; level.Seed = seed;
                return level;
            }
            return null;
        }

        // Bölge 25-28.
        private static SandboxLevel GenerateBatch3(string mech, int diff, int seed, Rng r, int limit)
        {
            int colors = ColorCount[diff];
            for (int attempt = 0; attempt < 300; attempt++)
            {
                var must = mech == "solstice" ? new List<WeatherType> { WeatherType.Sun, WeatherType.Moon } : new List<WeatherType>();
                var rest = Shuffle(Enumerable.Range(0, 6).Select(x => (WeatherType)x).Where(x => !must.Contains(x)).ToList(), r);
                var types = must.Concat(rest).Take(colors).ToList();
                var pool = Shuffle(types.SelectMany(t => new[] { t, t, t, t }).ToList(), r);
                var tubes = new List<List<WeatherType>>();
                for (int t = 0; t < colors; t++) tubes.Add(pool.Skip(t * SandboxRules.Capacity).Take(SandboxRules.Capacity).ToList());
                tubes.Add(new List<WeatherType>()); tubes.Add(new List<WeatherType>());
                var p = new SandboxProps();
                if (mech == "jet")
                {
                    // Yerler sabit, içerik kayar (Efe'nin kararı): kayma bir kuyu (ve zorlarda bir kara bulut) yerine denk gelince önem kazanır.
                    p.JetEvery = 4;
                    var slots = Shuffle(Enumerable.Range(0, tubes.Count).ToList(), r);
                    p.Well = new[] { slots[0] };
                    if (diff >= 1) p.Dark = new[] { slots[1] };
                }
                if (mech == "tilt") p.Tilts = 2;
                if (mech == "solstice") p.DayEvery = 5;
                if (mech == "seasons") p.Seasons = new string(Shuffle(types.ToList(), r).Select(SandboxRules.ToCode).ToArray());
                var level = new SandboxLevel { Tubes = tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())).ToArray(), Props = p };
                var st = SandboxRules.Create(level);
                if (Enumerable.Range(0, st.Config.N).Any(i => SandboxRules.FullColour(st, i).HasValue)) continue;
                var sol = SandboxRules.Solve(st, limit);
                if (sol == null || sol.Count < colors * 2) continue;
                if (!MechanicMatters(level, mech, sol)) continue;
                level.Solution = sol.Count; level.Seed = seed;
                return level;
            }
            return null;
        }

        // Köylü Siparişleri: siparişteki havalar tahtaya fazladan eklenir (renk sayısı 4'ün katı olmaz), sepet tahtadan çıkarır.
        private static SandboxLevel GenerateOrders(int diff, int seed, Rng r, int limit)
        {
            // 5 renk + 3 siparişte (10 tüp) çözücü saatlerce arıyor: en çok 4 renk, zorluk siparişlerden gelir (Efe, 2026-12-02: "oynayan mantığını anlasın yeter").
            int colors = Math.Min(ColorCount[diff], 4), count = diff == 0 ? 1 : diff == 1 ? 2 : 3;
            for (int attempt = 0; attempt < 300; attempt++)
            {
                var types = Shuffle(Enumerable.Range(0, 6).Select(x => (WeatherType)x).ToList(), r).Take(colors).ToList();
                var orders = new List<string>(); var extra = new List<WeatherType>();
                for (int k = 0; k < count; k++)
                {
                    var o = Enumerable.Range(0, 2 + r.Below(2)).Select(_ => types[r.Below(types.Count)]).ToList();
                    orders.Add(new string(o.Select(SandboxRules.ToCode).ToArray())); extra.AddRange(o);
                }
                var pool = Shuffle(types.SelectMany(t => new[] { t, t, t, t }).Concat(extra).ToList(), r);
                var tubes = new List<List<WeatherType>>();
                for (int t = 0; t * SandboxRules.Capacity < pool.Count; t++) tubes.Add(pool.Skip(t * SandboxRules.Capacity).Take(SandboxRules.Capacity).ToList());
                tubes.Add(new List<WeatherType>());
                var p = new SandboxProps { Basket = tubes.Count, Orders = orders.ToArray() };
                tubes.Add(new List<WeatherType>()); // sepet en sağda
                var level = new SandboxLevel { Tubes = tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())).ToArray(), Props = p };
                var st = SandboxRules.Create(level);
                if (Enumerable.Range(0, st.Config.N).Any(i => SandboxRules.Complete(st, i))) continue;
                var sol = SandboxRules.Solve(st, limit);
                if (sol == null || sol.Count < colors * 2) continue;
                if (!MechanicMatters(level, "orders", sol)) continue;
                level.Solution = sol.Count; level.Seed = seed;
                return level;
            }
            return null;
        }

        // Ortak Gök: kural aynı, tahta ortak. 4 oyuncunun her biri en az bir kez sıra alsın diye çözüm en az CoopMinMoves hamle.
        public const int CoopMinMoves = 3 * SandboxRules.TurnMoves + 1;

        private static SandboxLevel GenerateCoop(int diff, int seed, Rng r, int limit)
        {
            int colors = ColorCount[diff];
            for (int attempt = 0; attempt < 300; attempt++)
            {
                var types = Shuffle(Enumerable.Range(0, 6).Select(x => (WeatherType)x).ToList(), r).Take(colors).ToList();
                var pool = Shuffle(types.SelectMany(t => new[] { t, t, t, t }).ToList(), r);
                var tubes = new List<List<WeatherType>>();
                for (int t = 0; t < colors; t++) tubes.Add(pool.Skip(t * SandboxRules.Capacity).Take(SandboxRules.Capacity).ToList());
                tubes.Add(new List<WeatherType>()); tubes.Add(new List<WeatherType>());
                var level = new SandboxLevel { Tubes = tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())).ToArray(), Props = new SandboxProps() };
                var st = SandboxRules.Create(level);
                if (Enumerable.Range(0, st.Config.N).Any(i => SandboxRules.Complete(st, i))) continue;
                var sol = SandboxRules.Solve(st, limit);
                if (sol == null || sol.Count < Math.Max(colors * 2, CoopMinMoves)) continue;
                level.Solution = sol.Count; level.Seed = seed;
                return level;
            }
            return null;
        }

        // Canlı Hava: seçilen hava aynı tahtaya bilinen bir mekaniği ekler (Efe'nin kararı, 2026-11-29):
        // Güneşli: güneşler buhar olur. Yağmurlu: içinde yağmur olan tüpler çisenti. Karlı: içinde kar olan tüpler kırağı. Rüzgârlı: üreticinin seçtiği bağlar.
        public static SandboxLevel WithWeather(SandboxLevel plain, LiveWeather weather, int[] windLinks)
        {
            var p = CopyProps(plain.Props); var tubes = (string[])plain.Tubes.Clone();
            int[] With(char ch) { var a = Enumerable.Range(0, tubes.Length).Where(i => tubes[i].IndexOf(ch) >= 0).ToArray(); return a.Length > 0 ? a : null; }
            switch (weather)
            {
                case LiveWeather.Sunny: tubes = tubes.Select(x => x.Replace('a', 'i')).ToArray(); break;
                case LiveWeather.Rainy: p.Drizzle = With('b'); break;
                case LiveWeather.Snowy: p.Frost = With('c'); break;
                case LiveWeather.Windy: p.Links = windLinks; break;
            }
            var level = new SandboxLevel { Tubes = tubes, Props = p };
            var st = SandboxRules.Create(level);
            level.Tubes = st.Tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())).ToArray(); // buhar üste çıkmış haliyle
            return level;
        }

        // Bir temel tahta + 4 hava varyantı. Her varyant çözülebilir olmalı ve havanın mekaniği çözümü değiştirmeli (Efe'nin kararı).
        private static (SandboxLevel plain, SandboxLevel[] variants) GenerateLive(int diff, int seed, int limit = 250000)
        {
            var r = new Rng(seed);
            // Karlı varyantta kırağı sayaçları durum sayısını büyütüyor: en çok 4 renk; zorluk ikinci rüzgâr bağından gelir.
            int colors = Math.Min(ColorCount[diff], 4), pairs = diff < 2 ? 1 : 2;
            for (int attempt = 0; attempt < 200; attempt++)
            {
                var must = new List<WeatherType> { WeatherType.Sun, WeatherType.Rain, WeatherType.Snow };
                var rest = Shuffle(new List<WeatherType> { WeatherType.Wind, WeatherType.Moon, WeatherType.Lightning }, r);
                var types = must.Concat(rest).Take(colors).ToList();
                var pool = Shuffle(types.SelectMany(t => new[] { t, t, t, t }).ToList(), r);
                var tubes = new List<List<WeatherType>>();
                for (int t = 0; t < colors; t++) tubes.Add(pool.Skip(t * SandboxRules.Capacity).Take(SandboxRules.Capacity).ToList());
                tubes.Add(new List<WeatherType>()); tubes.Add(new List<WeatherType>());
                var plain = new SandboxLevel { Tubes = tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())).ToArray(), Props = new SandboxProps() };
                var st = SandboxRules.Create(plain);
                if (Enumerable.Range(0, st.Config.N).Any(i => SandboxRules.FullColour(st, i).HasValue)) continue;
                var plainSol = SandboxRules.Solve(st, limit);
                if (plainSol == null || plainSol.Count < colors * 2) continue;
                var variants = new SandboxLevel[4];
                foreach (LiveWeather w in Enum.GetValues(typeof(LiveWeather)))
                {
                    for (int tryLinks = 0; tryLinks < (w == LiveWeather.Windy ? 8 : 1) && variants[(int)w] == null; tryLinks++)
                    {
                        int[] links = null;
                        if (w == LiveWeather.Windy) links = Shuffle(Enumerable.Range(0, colors).ToList(), r).Take(pairs * 2).ToArray();
                        var v = WithWeather(plain, w, links);
                        var vs = SandboxRules.Create(v);
                        if (Enumerable.Range(0, vs.Config.N).Any(i => SandboxRules.Complete(vs, i))) continue;
                        var sol = SandboxRules.Solve(vs, limit);
                        if (sol == null || !ChangesSolution(v, plain, sol)) continue;
                        v.Solution = sol.Count; v.Seed = seed;
                        variants[(int)w] = v;
                    }
                    if (variants[(int)w] == null) break;
                }
                if (variants.Any(v => v == null)) continue;
                plain.Solution = plainSol.Count; plain.Seed = seed;
                return (plain, variants);
            }
            return (null, null);
        }

        public static (List<SandboxLevel> plain, List<SandboxLevel>[] variants) RegionLive(int regionNumber)
        {
            var result = new List<(int diff, SandboxLevel plain, SandboxLevel[] variants)>();
            var seen = new HashSet<string>();
            int seed = regionNumber * 1000;
            foreach (int diff in Difficulties)
            {
                (SandboxLevel plain, SandboxLevel[] variants) found = (null, null);
                while (found.plain == null)
                {
                    seed++;
                    var candidate = GenerateLive(diff, seed);
                    if (candidate.plain != null && seen.Add(string.Join("/", candidate.plain.Tubes))) found = candidate;
                    if (seed > regionNumber * 1000 + 900) throw new InvalidOperationException($"live zorluk {diff}: bölüm bulunamadı");
                }
                result.Add((diff, found.plain, found.variants));
                Debug.Log($"CLOUDORA_SANDBOX_LEVEL {regionNumber} live zorluk {diff}: tohum {seed}, temel {found.plain.Solution}, varyant " + string.Join(", ", found.variants.Select(v => v.Solution)));
            }
            var ordered = result.OrderBy(x => x.diff).ThenBy(x => x.plain.Solution).ToList();
            var byWeather = new List<SandboxLevel>[4];
            for (int w = 0; w < 4; w++) byWeather[w] = ordered.Select(x => x.variants[w]).ToList();
            return (ordered.Select(x => x.plain).ToList(), byWeather);
        }

        // Birleşik Kaplar başlangıçta dengede olmalı (ilk hamleden önce akış olmasın).
        private static bool Stable(SandboxState s)
        {
            foreach (var pipe in s.Config.Pipes) if (Math.Abs(s.Tubes[pipe[0]].Count - s.Tubes[pipe[1]].Count) >= 2) return false;
            return true;
        }

        public static SandboxProps CopyProps(SandboxProps p) => new()
        {
            Dark = p.Dark, Frost = p.Frost, Tornado = p.Tornado, Drizzle = p.Drizzle, Well = p.Well, Thin = p.Thin, Mirror = p.Mirror, Mill = p.Mill,
            Links = p.Links, Seal = p.Seal, Storm = p.Storm, Drip = p.Drip, Every = p.Every,
            Pipes = p.Pipes, Reaction = p.Reaction, Queue = p.Queue, QueueEvery = p.QueueEvery, Echo = p.Echo, EchoDelay = p.EchoDelay,
            Thermo = p.Thermo, RainbowBirth = p.RainbowBirth, LightningChain = p.LightningChain, Breath = p.Breath,
            JetEvery = p.JetEvery, Tilts = p.Tilts, DayEvery = p.DayEvery, Seasons = p.Seasons,
            Basket = p.Basket, Orders = p.Orders, Players = p.Players
        };

        public static SandboxProps WithoutMechanic(SandboxProps p, string mech)
        {
            var q = CopyProps(p);
            switch (mech)
            {
                case "pipes": q.Pipes = null; break;
                case "reaction": q.Reaction = false; break;
                case "bulletin": q.Queue = null; break;
                case "echo": q.Echo = null; break;
                case "thermo": q.Thermo = null; break;
                case "rainbow": q.RainbowBirth = false; break;
                case "lightning": q.LightningChain = false; break;
                case "breath": q.Breath = null; break;
                case "jet": q.JetEvery = 0; break;
                case "tilt": q.Tilts = 0; break;
                case "solstice": q.DayEvery = 0; break;
                case "seasons": q.Seasons = null; break;
                case "orders": q.Basket = -1; q.Orders = null; break;
                default: throw new ArgumentException("Bilinmeyen mekanik: " + mech);
            }
            return q;
        }

        // Mekanik çözümde gerçekten devrede mi: olay en az bir kez olmalı ve mekanik kapatılınca aynı çözüm bozulmalı.
        public static bool MechanicMatters(SandboxLevel level, string mech, List<(int from, int to)> sol)
        {
            var on = SandboxRules.Create(level); bool happened = false;
            foreach (var (a, b) in sol)
            {
                var res = SandboxRules.Apply(on, a, b);
                if (res == null) return false;
                happened |= mech switch
                {
                    "pipes" => res.Flows.Count > 0,
                    "reaction" => res.Reacted,
                    "bulletin" => res.Placed >= 0,
                    "echo" => res.Echoed.Count > 0,
                    "thermo" => res.Thermo.Count > 0,
                    "rainbow" => res.Rainbow >= 0,
                    "lightning" => res.Struck.Count > 0,
                    "breath" => res.Breathed >= 0,
                    "jet" => res.Shifted,
                    "tilt" => res.Tilted,
                    "solstice" => SandboxRules.IsNight(on),
                    "seasons" => res.SeasonDone.Count > 0,
                    "orders" => res.Delivered >= 0,
                    _ => false
                };
            }
            if (!happened || !SandboxRules.Solved(on)) return false;
            return ChangesSolution(level, new SandboxLevel { Tubes = level.Tubes, Props = WithoutMechanic(level.Props, mech) }, sol);
        }

        // Mekanikli tahtanın çözümü (sol) mekaniksiz tahtada bozuluyor mu, ya da en kısa çözüm değişiyor mu.
        public static bool ChangesSolution(SandboxLevel level, SandboxLevel offLevel, List<(int from, int to)> sol)
        {
            var off = SandboxRules.Create(offLevel);
            foreach (var (a, b) in sol)
            {
                if (!SandboxRules.CanApply(off, a, b)) return true;
                SandboxRules.Apply(off, a, b);
            }
            if (!SandboxRules.Solved(off)) return true;
            // Aynı çözüm mekaniksiz de geçiyorsa, mekanik en azından çözümü değiştirmeli: mekaniksiz en kısa çözüm daha kısa olmalı.
            var offSol = SandboxRules.Solve(SandboxRules.Create(offLevel), 250000);
            if (offSol == null) return false;
            if (offSol.Count < sol.Count) return true;
            // Ters yön: mekaniksiz bulunan en iyi çözüm mekanikli kurallarda geçmiyorsa, mekanik çözümü değiştiriyor demektir.
            var back = SandboxRules.Create(level);
            foreach (var (a, b) in offSol) { if (!SandboxRules.CanApply(back, a, b)) return true; SandboxRules.Apply(back, a, b); }
            return !SandboxRules.Solved(back);
        }

        public static List<SandboxLevel> RegionExtra(string mech, int regionNumber)
        {
            var result = new List<(int diff, SandboxLevel level)>();
            var seen = new HashSet<string>();
            int seed = regionNumber * 1000;
            foreach (int diff in Difficulties)
            {
                SandboxLevel level = null;
                while (level == null)
                {
                    seed++;
                    var candidate = GenerateExtra(mech, diff, seed);
                    if (candidate != null && seen.Add(string.Join("/", candidate.Tubes) + SandboxCodeWriter.Props(candidate.Props))) level = candidate;
                    if (seed > regionNumber * 1000 + 900) throw new InvalidOperationException($"{mech} zorluk {diff}: bölüm bulunamadı");
                }
                result.Add((diff, level));
                Debug.Log($"CLOUDORA_SANDBOX_LEVEL {regionNumber} {mech} zorluk {diff}: tohum {seed}, {level.Solution} hamle");
            }
            return result.OrderBy(x => x.diff).ThenBy(x => x.level.Solution).Select(x => x.level).ToList();
        }

        [MenuItem("Cloudora/Test Alanı/Ek Bölgeleri Üret (17+)")]
        public static void GenerateExtraFromMenu() => WriteExtra();

        // Batch: Unity.exe -batchmode -quit -projectPath <proje> -executeMethod Cloudora.Editor.Sandbox.SandboxLevelGenerator.RunBatchExtra
        public static void RunBatchExtra()
        {
            try { WriteExtra(); Debug.Log("CLOUDORA_SANDBOX_EXTRA PASS"); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("CLOUDORA_SANDBOX_EXTRA FAIL " + e); EditorApplication.Exit(1); }
        }

        public static void WriteExtra()
        {
            var live = new List<SandboxLevel>[4];
            var sb = new StringBuilder();
            sb.Append("// <auto-generated>\r\n// Cloudora.Editor.Sandbox.SandboxLevelGenerator.WriteExtra tarafından üretildi. Elle düzenlemeyin.\r\n// </auto-generated>\r\n");
            sb.Append("namespace Cloudora.Sandbox\r\n{\r\n    public static partial class SandboxCatalog\r\n    {\r\n        private static readonly SandboxLevel[][] GeneratedLevelsExtra =\r\n        {\r\n");
            // Daha önce üretilmiş bölgeler korunur (her parti yalnızca yeni bölgeleri üretir). Hepsini yeniden üretmek için: -sandboxRegenerateAll
            bool all = Environment.GetCommandLineArgs().Contains("-sandboxRegenerateAll");
            int keep = all ? 0 : SandboxCatalog.GeneratedExtraRegions;
            for (int region = SandboxCatalog.BaseRegionCount; region < SandboxCatalog.RegionIds.Length; region++)
            {
                string id = SandboxCatalog.RegionIds[region];
                bool kept = region - SandboxCatalog.BaseRegionCount < keep;
                List<SandboxLevel> levels;
                if (id == SandboxCatalog.LiveId)
                {
                    if (kept && SandboxCatalog.GeneratedLiveVariants == SandboxCatalog.LevelsPerRegion)
                    {
                        levels = Enumerable.Range(0, SandboxCatalog.LevelsPerRegion).Select(l => SandboxCatalog.Level(region, l)).ToList();
                        for (int w = 0; w < 4; w++) live[w] = Enumerable.Range(0, SandboxCatalog.LevelsPerRegion).Select(l => SandboxCatalog.LiveLevel(l, (LiveWeather)w)).ToList();
                    }
                    else (levels, live) = RegionLive(region + 1);
                }
                else levels = kept
                    ? Enumerable.Range(0, SandboxCatalog.LevelsPerRegion).Select(l => SandboxCatalog.Level(region, l)).ToList()
                    : RegionExtra(id, region + 1);
                sb.Append($"            new[] // {region + 1}. {id}\r\n            {{\r\n");
                foreach (var level in levels)
                    sb.Append("                new SandboxLevel { Tubes = new[] { ")
                      .Append(string.Join(", ", level.Tubes.Select(t => "\"" + t + "\"")))
                      .Append(" }, Props = ").Append(SandboxCodeWriter.Props(level.Props))
                      .Append($", Solution = {level.Solution}, Seed = {level.Seed} }},\r\n");
                sb.Append("            },\r\n");
                Debug.Log($"CLOUDORA_SANDBOX_REGION {region + 1} {id}: " + string.Join(", ", levels.Select(l => l.Solution)));
            }
            sb.Append("        };\r\n\r\n        // Canlı Hava varyantları: [hava (Güneşli, Yağmurlu, Karlı, Rüzgârlı)][bölüm]\r\n        private static readonly SandboxLevel[][] GeneratedLiveWeather =\r\n        {\r\n");
            for (int w = 0; w < 4; w++)
            {
                sb.Append($"            new[] // {(LiveWeather)w}\r\n            {{\r\n");
                foreach (var level in live[w] ?? new List<SandboxLevel>())
                    sb.Append("                new SandboxLevel { Tubes = new[] { ")
                      .Append(string.Join(", ", level.Tubes.Select(t => "\"" + t + "\"")))
                      .Append(" }, Props = ").Append(SandboxCodeWriter.Props(level.Props))
                      .Append($", Solution = {level.Solution}, Seed = {level.Seed} }},\r\n");
                sb.Append("            },\r\n");
                if (live[w] != null) Debug.Log($"CLOUDORA_SANDBOX_LIVE {(LiveWeather)w}: " + string.Join(", ", live[w].Select(l => l.Solution)));
            }
            sb.Append("        };\r\n    }\r\n}\r\n");
            File.WriteAllText(ExtraOutputPath, sb.ToString(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(ExtraOutputPath);
        }
    }
}

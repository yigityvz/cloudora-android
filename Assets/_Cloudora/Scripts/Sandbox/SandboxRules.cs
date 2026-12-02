using System;
using System.Collections.Generic;
using System.Text;
using Cloudora.Puzzle;

namespace Cloudora.Sandbox
{
    // Test Alanı'nın kural modeli. Cloudora_v4.5.0_Sunum.html içindeki modelin (CL) birebir aktarımıdır.
    // Ana oyunun kurallarından (PuzzleRules, CloudContainerView.CanReceive) bağımsızdır; ana 100 bölümde kullanılmaz.
    [Serializable]
    public sealed class SandboxProps
    {
        public int[] Dark, Frost, Tornado, Drizzle, Well, Thin, Mirror, Mill;
        public int[] Links;          // çiftler: a0,b0,a1,b1...
        public int[][] Seal;         // [tüp, mühür rengi]
        public int[][] Storm;        // [tüp, hamle sınırı]
        public int[][] Drip;         // [tüp, hedef tüp]
        public int Every = 3;        // Sağanak: kaç hamlede bir damlar
        // Bölge 17-20 (Efe'nin isteği, 2026-11-28)
        public int[] Pipes;          // Birleşik Kaplar, çiftler: a0,b0,a1,b1...
        public bool Reaction;        // Erime Tepkimesi: kar güneş üstünde yağmur, yağmur ay üstünde kar olur
        public string Queue;         // Hava Durumu Bülteni: düşecek havalar, sırayla (harf kodları)
        public int QueueEvery = 3;   // Bülten: kaç döküm hamlesinde bir hava düşer
        public int[] Echo;           // Yankı rozetli tüpler
        public int EchoDelay = 2;    // Yankı: kaç hamle sonra tekrarlanır
        // Bölge 21-24 (Efe'nin 2026-11-28 listesi)
        public int[] Thermo;         // Termometre Bulutu: sıcaklık = güneş - kar; +2'de kar yağmur, -2'de yağmur kar olur
        public bool RainbowBirth;    // Gökkuşağı Doğumu: yan yana güneş ve yağmur tamamlanınca gökkuşağı (joker) doğar
        public bool LightningChain;  // Şimşek Zinciri: şimşekle tamamlanan tüp komşularındaki engelleri kaldırır
        public int[][] Breath;       // Nefes Alan Bulut: [tüp, başlangıç kapasitesi]
        // Bölge 25-28 (Efe'nin 2026-11-28 listesi)
        public int JetEvery;         // Jet Akımı: her N hamlede içerikler bir tüp sağa kayar (yerler ve rozetler sabit)
        public int Tilts;            // Eğ: bölüm başına hak; tamamlanmamış tüplerde alt ile üst yer değiştirir
        public int DayEvery;         // Gün Dönümü: her N hamlede gündüz/gece; gündüz ay, gece güneş alınamaz
        public string Seasons;       // Mevsim Takvimi: renk sırası (harf kodları); tüp yalnızca sırası gelince tamamlanır
        // Bölge 29-31 (Efe'nin 2026-11-28 listesi)
        public int Basket = -1;      // Köylü Siparişleri: sepet tüpü (-1: yok)
        public string[] Orders;      // siparişler sırayla; her sipariş sepete bu sırayla konacak havalar (harf kodları, en çok 3)
        public int Players;          // Ortak Gök: oyuncu sayısı (2-4, oyuna girerken seçilir); sırayla TurnMoves hamle
    }

    [Serializable]
    public sealed class SandboxLevel
    {
        public string[] Tubes;       // alttan üste, harf kodları (SandboxRules.FromCode)
        public SandboxProps Props = new();
        public int Solution;         // en kısa çözüm uzunluğu (üretici yazar)
        public int Seed;
    }

    public sealed class SandboxConfig
    {
        public int N, Every;
        public bool[] Dark, Frost, Tornado, Drizzle, Well, Thin, Mirror, Mill;
        public int[] Link, Seal, Storm, Drip;
        public bool HasStorm, HasDrip;
        public int[][] Pipes = new int[0][];
        public bool Reaction;
        public WeatherType[] Queue = new WeatherType[0];
        public int QueueEvery = 3, EchoDelay = 2;
        public bool[] Echo;
        public bool HasQueue => Queue.Length > 0;
        public bool[] Thermo;
        public bool RainbowBirth, LightningChain;
        public int[] BreathStart;    // -1: nefes almaz
        public bool HasBreath;
        public int JetEvery, Tilts, DayEvery;
        public WeatherType[] Seasons = new WeatherType[0];
        public bool HasSeasons => Seasons.Length > 0;
        public int Basket = -1;
        public WeatherType[][] Orders = new WeatherType[0][];
        public bool HasOrders => Orders.Length > 0;
        public int Players;
    }

    public struct SandboxEcho
    {
        public int From, To, Due;   // Due: tekrarın yapılacağı hamle sayısı (state.Moves)
    }

    public sealed class SandboxState
    {
        public SandboxConfig Config;
        public List<WeatherType>[] Tubes;
        public int[] Timer;
        public bool[] Iced, Open, Done;
        public int Moves;            // oyuncunun döküm hamleleri (bülten yerleştirmesi sayılmaz)
        public bool Failed;
        public int QueueIndex;       // bültende sıradaki havanın indeksi
        public bool Pending;         // bir hava düştü, oyuncunun yerini seçmesi bekleniyor
        public List<SandboxEcho> Echoes = new();
        public int[] Caps;           // tüp kapasiteleri (İnce 2, Nefes Alan Bulut değişken, diğerleri 4)
        public bool[] FrostOff, DarkOff; // Şimşek Zinciri ile kalkan kırağı ve kara bulut
        public bool[] RainbowPairs;  // Gökkuşağı Doğumu: i ile i+1 çifti için bir kez
        public int TiltsLeft;        // Eğ: kalan hak
        public int SeasonIndex;      // Mevsim Takvimi: sıradaki mevsim
        public bool[] SeasonDone;    // Mevsim Takvimi: tamamlanıp kilitlenen tüpler
        public int OrderIndex;       // Köylü Siparişleri: sıradaki sipariş
        public int[] Scores;         // Ortak Gök: her oyuncunun tamamladığı tüp sayısı

        public SandboxState Clone()
        {
            var tubes = new List<WeatherType>[Tubes.Length];
            for (int i = 0; i < tubes.Length; i++) tubes[i] = new List<WeatherType>(Tubes[i]);
            return new SandboxState
            {
                Config = Config, Tubes = tubes, Timer = (int[])Timer.Clone(), Iced = (bool[])Iced.Clone(),
                Open = (bool[])Open.Clone(), Done = (bool[])Done.Clone(), Moves = Moves, Failed = Failed,
                QueueIndex = QueueIndex, Pending = Pending, Echoes = new List<SandboxEcho>(Echoes),
                Caps = (int[])Caps.Clone(), FrostOff = (bool[])FrostOff.Clone(), DarkOff = (bool[])DarkOff.Clone(), RainbowPairs = (bool[])RainbowPairs.Clone(),
                TiltsLeft = TiltsLeft, SeasonIndex = SeasonIndex, SeasonDone = (bool[])SeasonDone.Clone(),
                OrderIndex = OrderIndex, Scores = (int[])Scores.Clone()
            };
        }
    }

    public sealed class SandboxMoveResult
    {
        public int From, To, Count, Linked = -1, LinkedCount;
        public readonly List<int> Shuffled = new(), Iced = new(), Thawed = new(), Milled = new(), Dripped = new(), Opened = new();
        public bool Mirrored, Failed, Completed;
        public readonly List<(int from, int to, WeatherType type)> Flows = new();   // Birleşik Kaplar
        public readonly List<(int from, int to, int count)> Echoed = new();          // gelen yankılar
        public bool Reacted, Dropped;   // Erime Tepkimesi; bültenden hava düştü
        public int Placed = -1;         // bülten yerleştirmesinin hedefi
        public readonly List<int> Thermo = new(), Struck = new();     // dönüşen termometre tüpleri; şimşeğin engelini kaldırdığı tüpler
        public int Rainbow = -1;        // gökkuşağının doğduğu tüp
        public int Breathed = -1, BreathDelta; // nefes alan tüp ve kapasite değişimi
        public bool Shifted, Tilted;    // Jet Akımı kaydırdı; Eğ yapıldı
        public readonly List<int> SeasonDone = new(); // bu hamlede mevsimi gelip kilitlenen tüpler
        public int Delivered = -1;      // Köylü Siparişleri: bu hamlede tamamlanıp sepetten çıkan siparişin indeksi
    }

    public static class SandboxRules
    {
        public const int Capacity = 4, ThinCapacity = 2, FrostLimit = 3;

        // HTML harf kodu: a-f renkler (Güneş..Şimşek), i Buhar, j Kum, k Prizma.
        public static WeatherType FromCode(char ch) => ch switch
        {
            'i' => WeatherType.Steam,
            'j' => WeatherType.Sand,
            'k' => WeatherType.Prism,
            _ when ch >= 'a' && ch <= 'g' => (WeatherType)(ch - 'a'), // g: Gökkuşağı (bölge 22)
            _ => throw new ArgumentException("Bilinmeyen Test Alanı hava kodu: " + ch)
        };

        public static char ToCode(WeatherType w) => w switch
        {
            WeatherType.Steam => 'i',
            WeatherType.Sand => 'j',
            WeatherType.Prism => 'k',
            _ when (int)w >= 0 && (int)w <= 6 => (char)('a' + (int)w),
            _ => throw new ArgumentException("Test Alanı'nda kullanılmayan hava: " + w)
        };

        // HTML modelindeki sayısal kod (Hortum karışımı bu sayılarla hesaplanır).
        private static int HtmlCode(WeatherType w) => w switch
        {
            WeatherType.Steam => 8,
            WeatherType.Sand => 9,
            WeatherType.Prism => 10,
            _ => (int)w
        };

        public static SandboxState Create(SandboxLevel level)
        {
            int n = level.Tubes.Length;
            var p = level.Props ?? new SandboxProps();
            bool[] Flag(int[] list) { var a = new bool[n]; if (list != null) foreach (int i in list) a[i] = true; return a; }
            int[] Fill(int value) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = value; return a; }
            var c = new SandboxConfig
            {
                N = n, Every = p.Every > 0 ? p.Every : 3,
                Dark = Flag(p.Dark), Frost = Flag(p.Frost), Tornado = Flag(p.Tornado), Drizzle = Flag(p.Drizzle),
                Well = Flag(p.Well), Thin = Flag(p.Thin), Mirror = Flag(p.Mirror), Mill = Flag(p.Mill),
                Link = Fill(-1), Seal = Fill(-1), Storm = Fill(0), Drip = Fill(-1)
            };
            if (p.Links != null)
                for (int k = 0; k + 1 < p.Links.Length; k += 2) { c.Link[p.Links[k]] = p.Links[k + 1]; c.Link[p.Links[k + 1]] = p.Links[k]; }
            if (p.Seal != null) foreach (var e in p.Seal) c.Seal[e[0]] = e[1];
            if (p.Storm != null) foreach (var e in p.Storm) c.Storm[e[0]] = e[1];
            if (p.Drip != null) foreach (var e in p.Drip) c.Drip[e[0]] = e[1];
            foreach (int x in c.Storm) if (x > 0) c.HasStorm = true;
            foreach (int x in c.Drip) if (x >= 0) c.HasDrip = true;
            var pipes = new List<int[]>();
            if (p.Pipes != null) for (int k = 0; k + 1 < p.Pipes.Length; k += 2) pipes.Add(new[] { p.Pipes[k], p.Pipes[k + 1] });
            c.Pipes = pipes.ToArray();
            c.Reaction = p.Reaction;
            if (!string.IsNullOrEmpty(p.Queue)) { c.Queue = new WeatherType[p.Queue.Length]; for (int k = 0; k < p.Queue.Length; k++) c.Queue[k] = FromCode(p.Queue[k]); }
            c.QueueEvery = p.QueueEvery > 0 ? p.QueueEvery : 3;
            c.Echo = Flag(p.Echo);
            c.EchoDelay = p.EchoDelay > 0 ? p.EchoDelay : 2;
            c.Thermo = Flag(p.Thermo);
            c.RainbowBirth = p.RainbowBirth; c.LightningChain = p.LightningChain;
            c.BreathStart = Fill(-1);
            if (p.Breath != null) foreach (var e in p.Breath) { c.BreathStart[e[0]] = e[1]; c.HasBreath = true; }
            c.JetEvery = Math.Max(0, p.JetEvery); c.Tilts = Math.Max(0, p.Tilts); c.DayEvery = Math.Max(0, p.DayEvery);
            if (!string.IsNullOrEmpty(p.Seasons)) { c.Seasons = new WeatherType[p.Seasons.Length]; for (int k = 0; k < p.Seasons.Length; k++) c.Seasons[k] = FromCode(p.Seasons[k]); }
            if (p.Orders != null && p.Orders.Length > 0 && p.Basket >= 0 && p.Basket < n)
            {
                c.Basket = p.Basket; c.Orders = new WeatherType[p.Orders.Length][];
                for (int k = 0; k < p.Orders.Length; k++) { c.Orders[k] = new WeatherType[p.Orders[k].Length]; for (int j = 0; j < p.Orders[k].Length; j++) c.Orders[k][j] = FromCode(p.Orders[k][j]); }
            }
            c.Players = p.Players >= 2 ? Math.Min(4, p.Players) : 0;

            var tubes = new List<WeatherType>[n];
            for (int i = 0; i < n; i++)
            {
                tubes[i] = new List<WeatherType>();
                foreach (char ch in level.Tubes[i]) tubes[i].Add(FromCode(ch));
                Settle(tubes[i]); // buhar üste, kum dibe (veri nasıl yazılmış olursa olsun)
            }
            var caps = new int[n];
            for (int i = 0; i < n; i++) caps[i] = c.BreathStart[i] >= 0 ? c.BreathStart[i] : c.Thin[i] ? ThinCapacity : Capacity;
            return new SandboxState
            {
                Config = c, Tubes = tubes, Timer = new int[n], Iced = new bool[n], Open = new bool[n], Done = new bool[n],
                Caps = caps, FrostOff = new bool[n], DarkOff = new bool[n], RainbowPairs = new bool[Math.Max(0, n - 1)],
                TiltsLeft = c.Tilts, SeasonDone = new bool[n], Scores = new int[4]
            };
        }

        public static int Cap(SandboxState s, int i) => s.Caps[i];
        public const int BreathMin = 2, BreathMax = 6;
        public static bool IsDark(SandboxState s, int i) => s.Config.Dark[i] && !s.DarkOff[i];
        public static bool IsFrost(SandboxState s, int i) => s.Config.Frost[i] && !s.FrostOff[i];
        private static int TopCode(SandboxState s, int i) { var t = s.Tubes[i]; return t.Count > 0 ? (int)t[t.Count - 1] : -1; }
        public static bool Locked(SandboxState s, int i) => s.Iced[i] || (s.Config.Seal[i] >= 0 && !s.Open[i]);

        public static int TopGroup(List<WeatherType> t)
        {
            if (t.Count == 0) return 0;
            var c = t[t.Count - 1]; int n = 0;
            for (int k = t.Count - 1; k >= 0 && t[k] == c; k--) n++;
            return n;
        }

        // Tamamlanmış: kapasitesi kadar dolu ve tek renk (gökkuşağı her rengin yerine geçer). İnce bulut hiç tamamlanmaz, boş kalmalı.
        public static bool Complete(SandboxState s, int i) => CompleteColour(s, i).HasValue;

        public static WeatherType? CompleteColour(SandboxState s, int i)
        {
            if (s.Config.HasSeasons && !s.SeasonDone[i]) return null; // Mevsim Takvimi: yalnızca sırası gelip kilitlenen tüp tamamlanmış sayılır
            return FullColour(s, i);
        }

        // Kapasitesi kadar dolu ve tek renk mi (mevsim sırasına bakmadan).
        public static WeatherType? FullColour(SandboxState s, int i)
        {
            var t = s.Tubes[i];
            if (s.Config.Thin[i] || t.Count == 0 || t.Count != s.Caps[i] || t[0] == WeatherType.Prism) return null;
            WeatherType? colour = null;
            foreach (var w in t) { if (w == WeatherType.Rainbow) continue; if (colour.HasValue && colour.Value != w) return null; colour = w; }
            return colour;
        }

        // Sıcak Buhar en üste çıkar, Kum dibe çöker; diğerleri sırasını korur.
        public static void Settle(List<WeatherType> t)
        {
            if (!t.Contains(WeatherType.Steam) && !t.Contains(WeatherType.Sand)) return;
            var sand = t.FindAll(x => x == WeatherType.Sand);
            var middle = t.FindAll(x => x != WeatherType.Sand && x != WeatherType.Steam);
            var steam = t.FindAll(x => x == WeatherType.Steam);
            t.Clear(); t.AddRange(sand); t.AddRange(middle); t.AddRange(steam);
        }

        private static bool Compatible(int srcTop, int dstTop) =>
            dstTop == -1 || dstTop == srcTop || srcTop == (int)WeatherType.Prism || dstTop == (int)WeatherType.Prism || srcTop == (int)WeatherType.Sand
            || srcTop == (int)WeatherType.Rainbow || dstTop == (int)WeatherType.Rainbow; // gökkuşağı dökerken de joker (Efe'nin kararı)

        // Erime Tepkimesi: kar güneşin, yağmur ayın üstüne konabilir (Efe'nin kararı, 2026-11-28).
        private static bool Reacts(int srcTop, int dstTop) =>
            (srcTop == (int)WeatherType.Snow && dstTop == (int)WeatherType.Sun) || (srcTop == (int)WeatherType.Rain && dstTop == (int)WeatherType.Moon);

        private static bool CanPour(SandboxState s, int srcTop, int dstTop) => Compatible(srcTop, dstTop) || (s.Config.Reaction && Reacts(srcTop, dstTop));

        public static int CanMove(SandboxState s, int a, int b)
        {
            var c = s.Config;
            if (s.Failed || s.Pending || a == b || a < 0 || b < 0 || a >= c.N || b >= c.N) return 0;
            if (Locked(s, a) || Locked(s, b)) return 0;
            if (Complete(s, a)) return 0; // tamamlanmış tüp kilitli, ana oyundaki gibi (Efe'nin kararı, 2026-11-28)
            if (c.DayEvery > 0 && s.Tubes[a].Count > 0)
            {
                // Gün Dönümü: gündüz ay, gece güneş kaynak olarak alınamaz.
                var top = s.Tubes[a][s.Tubes[a].Count - 1];
                if (IsNight(s) ? top == WeatherType.Sun : top == WeatherType.Moon) return 0;
            }
            if (IsDark(s, b)) return 0;   // Kara Bulut: içine konamaz
            if (c.Well[a]) return 0;   // Yağmur Kuyusu: içinden alınamaz
            if (a == c.Basket) return 0; // Köylü Siparişleri: sepetten geri alınmaz
            var A = s.Tubes[a]; var B = s.Tubes[b];
            if (A.Count == 0) return 0;
            int n = c.Drizzle[a] ? 1 : TopGroup(A); // Çisenti: tek tek
            if (b == c.Basket)
            {
                // Köylü Siparişleri: sepete yalnızca siparişte sıradaki hava konur, siparişte yazdığı kadar (Efe'nin kararı, 2026-11-29).
                if (s.OrderIndex >= c.Orders.Length) return 0;
                var order = c.Orders[s.OrderIndex]; var top = A[A.Count - 1]; int take = 0;
                while (take < n && B.Count + take < order.Length && order[B.Count + take] == top) take++;
                return take;
            }
            if (c.BreathStart[b] >= 0)
            {
                // Nefes Alan Bulut: her renk konabilir. Kapasite önce değişir, sonra dökülür (yoksa tüp hiç dolamazdı).
                int cap = BreathCap(s, (int)A[A.Count - 1], b);
                if (cap <= B.Count) return 0; // kapasite yüksekliğin altına inemez: hamle reddedilir
                return Math.Min(n, cap - B.Count);
            }
            if (B.Count >= Cap(s, b)) return 0;
            if (!CanPour(s, (int)A[A.Count - 1], TopCode(s, b))) return 0;
            int m = Math.Min(n, Cap(s, b) - B.Count);
            if (c.HasSeasons && s.SeasonIndex < c.Seasons.Length && B.Count + m == Cap(s, b))
            {
                // Mevsim Takvimi: sırası gelmemiş renk tüpü dolduramaz; son hava konmaz, tüp bekler (Efe'nin kararı, 2026-11-29).
                var w = A[A.Count - 1]; bool single = true;
                foreach (var x in B) if (x != w) { single = false; break; }
                if (single && w != c.Seasons[s.SeasonIndex]) m--;
            }
            return m;
        }

        // Aynı renk ya da boş tüp: +1 (en çok 6); farklı renk: -1 (en az 2).
        private static int BreathCap(SandboxState s, int srcTop, int b)
        {
            int top = TopCode(s, b);
            bool same = top == -1 || top == srcTop || top == (int)WeatherType.Rainbow || srcTop == (int)WeatherType.Rainbow;
            return same ? Math.Min(BreathMax, s.Caps[b] + 1) : Math.Max(BreathMin, s.Caps[b] - 1);
        }

        // Döner: Erime Tepkimesi gerçekleşti mi.
        private static bool Transfer(SandboxState s, int a, int b, int n)
        {
            var A = s.Tubes[a]; var B = s.Tubes[b];
            int baseCount = B.Count; var w = A[A.Count - 1];
            for (int k = 0; k < n; k++) { B.Add(A[A.Count - 1]); A.RemoveAt(A.Count - 1); }
            bool reacted = false;
            if (baseCount > 0) // Prizma: değdiği havanın rengini alır
            {
                var below = B[baseCount - 1];
                if (w == WeatherType.Prism && below != WeatherType.Prism) for (int k = baseCount; k < B.Count; k++) B[k] = below;
                else if (w != WeatherType.Prism && below == WeatherType.Prism) for (int k = baseCount - 1; k >= 0 && B[k] == WeatherType.Prism; k--) B[k] = w;
                else if (s.Config.Reaction && Reacts((int)w, (int)below))
                {
                    var into = w == WeatherType.Snow ? WeatherType.Rain : WeatherType.Snow;
                    for (int k = baseCount; k < B.Count; k++) B[k] = into;
                    reacted = true;
                }
            }
            Settle(B);
            return reacted;
        }

        // Termometre Bulutu: sıcaklık = güneş - kar. +2 ve üstünde içindeki kar yağmur, -2 ve altında yağmur kar olur; değişmeyene kadar.
        public static int Temperature(SandboxState s, int i)
        {
            int t = 0;
            foreach (var w in s.Tubes[i]) { if (w == WeatherType.Sun) t++; else if (w == WeatherType.Snow) t--; }
            return t;
        }

        private static void Thermometer(SandboxState s, SandboxMoveResult r)
        {
            var c = s.Config;
            for (int i = 0; i < c.N; i++)
            {
                if (!c.Thermo[i]) continue;
                for (int guard = 0; guard < 8; guard++)
                {
                    int temp = Temperature(s, i); var tube = s.Tubes[i]; bool changed = false;
                    for (int k = 0; k < tube.Count; k++)
                    {
                        if (temp >= 2 && tube[k] == WeatherType.Snow) { tube[k] = WeatherType.Rain; changed = true; }
                        else if (temp <= -2 && tube[k] == WeatherType.Rain) { tube[k] = WeatherType.Snow; changed = true; }
                    }
                    if (!changed) break;
                    if (r != null && !r.Thermo.Contains(i)) r.Thermo.Add(i);
                }
            }
        }

        // Birleşik Kaplar: yükseklik farkı 2 ve üstüyse yüksek tüpün en alttaki havası alçak tüpün dibine akar; denge olana kadar.
        private static void Flow(SandboxState s, SandboxMoveResult r)
        {
            var pipes = s.Config.Pipes;
            if (pipes.Length == 0) return;
            for (int guard = 0; guard < 64; guard++)
            {
                bool changed = false;
                foreach (var pipe in pipes)
                {
                    int hi = pipe[0], lo = pipe[1];
                    if (s.Tubes[lo].Count > s.Tubes[hi].Count) (hi, lo) = (lo, hi);
                    var H = s.Tubes[hi]; var L = s.Tubes[lo];
                    if (H.Count - L.Count < 2 || L.Count >= Cap(s, lo) || Complete(s, hi)) continue;
                    var w = H[0]; H.RemoveAt(0); L.Insert(0, w); Settle(H); Settle(L);
                    r?.Flows.Add((hi, lo, w)); changed = true;
                }
                if (!changed) return;
            }
        }

        // Hortum: FNV-1a + xorshift32; sonuç yalnızca tüpün içeriğine bağlı.
        private static bool Twist(SandboxState s, int i)
        {
            if (i < 0 || !s.Config.Tornado[i]) return false;
            var t = s.Tubes[i];
            if (t.Count < 2 || Complete(s, i)) return false;
            uint h = 2166136261;
            foreach (var w in t) h = unchecked((h ^ (uint)(HtmlCode(w) + 1)) * 16777619u);
            for (int k = t.Count - 1; k > 0; k--)
            {
                h ^= h << 13; h ^= h >> 17; h ^= h << 5;
                int j = (int)(h % (uint)(k + 1));
                (t[k], t[j]) = (t[j], t[k]);
            }
            Settle(t);
            return true;
        }

        public static SandboxMoveResult Move(SandboxState s, int a, int b)
        {
            var c = s.Config;
            int n = CanMove(s, a, b);
            if (n == 0) return null;
            var r = new SandboxMoveResult { From = a, To = b, Count = n };
            var w = s.Tubes[a][s.Tubes[a].Count - 1];
            var wasComplete = new bool[c.N];
            for (int i = 0; i < c.N; i++) wasComplete[i] = Complete(s, i);
            if (c.BreathStart[b] >= 0) { int cap = BreathCap(s, (int)w, b); r.Breathed = b; r.BreathDelta = cap - s.Caps[b]; s.Caps[b] = cap; }
            r.Reacted = Transfer(s, a, b, n);

            // Çift Yönlü Rüzgâr
            int p = c.Link[a];
            if (p >= 0 && p != b && b != c.Basket && !Locked(s, p) && !Complete(s, p) && !c.Well[p] && s.Tubes[p].Count > 0 && TopCode(s, p) == (int)w && s.Tubes[b].Count < Cap(s, b))
            {
                int extra = Math.Min(c.Drizzle[p] ? 1 : TopGroup(s.Tubes[p]), Cap(s, b) - s.Tubes[b].Count);
                Transfer(s, p, b, extra); r.Linked = p; r.LinkedCount = extra;
            }
            // Ayna Bulut: içine bir şey girince ters döner
            if (c.Mirror[b] && s.Tubes[b].Count > 1) { s.Tubes[b].Reverse(); Settle(s.Tubes[b]); r.Mirrored = true; }
            // Hortum
            foreach (int i in new[] { a, b, r.Linked }) if (Twist(s, i)) r.Shuffled.Add(i);
            // Değirmen: dokunulunca en alttaki en üste çıkar
            foreach (int i in Distinct(a, b, r.Linked))
            {
                if (i < 0 || !c.Mill[i] || s.Tubes[i].Count < 2 || Complete(s, i)) continue;
                var t = s.Tubes[i]; var bottom = t[0]; t.RemoveAt(0); t.Add(bottom); Settle(t); r.Milled.Add(i);
            }
            Flow(s, r);
            Thermometer(s, r);
            UpdateSeasons(s, r);
            Deliver(s, r);

            r.Completed = Complete(s, b);
            // Kırağı
            if (r.Completed)
            {
                for (int i = 0; i < c.N; i++) { if (c.Frost[i]) s.Timer[i] = 0; if (s.Iced[i]) { s.Iced[i] = false; r.Thawed.Add(i); } }
            }
            else
            {
                for (int i = 0; i < c.N; i++)
                {
                    if (!IsFrost(s, i) || s.Iced[i] || Complete(s, i)) continue;
                    if (i == a || i == b || i == r.Linked) { s.Timer[i] = 0; continue; }
                    if (++s.Timer[i] >= FrostLimit) { s.Iced[i] = true; s.Timer[i] = 0; r.Iced.Add(i); }
                }
            }

            s.Moves++;
            // Yankı: zamanı gelen tekrarlar yapılır; yapılamazsa söner. Otomatik tekrar yeni yankı doğurmaz (Efe'nin kararı).
            if (s.Echoes.Count > 0)
            {
                for (int k = 0; k < s.Echoes.Count; k++)
                {
                    var e = s.Echoes[k];
                    if (e.Due != s.Moves) continue;
                    int en = CanMove(s, e.From, e.To);
                    if (en > 0) { if (Transfer(s, e.From, e.To, en)) r.Reacted = true; Flow(s, r); r.Echoed.Add((e.From, e.To, en)); }
                }
                s.Echoes.RemoveAll(e => e.Due <= s.Moves);
            }
            if (c.Echo[a]) s.Echoes.Add(new SandboxEcho { From = a, To = b, Due = s.Moves + c.EchoDelay });
            // Sağanak: her N hamlede damlayan bulutun en üstündeki tek eleman hedefine düşer
            if (c.HasDrip && s.Moves % c.Every == 0)
            {
                for (int i = 0; i < c.N; i++)
                {
                    int tg = c.Drip[i];
                    if (tg < 0 || Locked(s, i) || Complete(s, i) || Locked(s, tg) || IsDark(s, tg) || s.Tubes[i].Count == 0 || s.Tubes[tg].Count >= Cap(s, tg)) continue;
                    if (!Compatible(TopCode(s, i), TopCode(s, tg))) continue;
                    Transfer(s, i, tg, 1); r.Dripped.Add(i);
                }
            }
            // Mühürlü Bulut: mühür rengindeki bir bulut tamamlanınca açılır
            for (int i = 0; i < c.N; i++)
            {
                if (c.Seal[i] < 0 || s.Open[i]) continue;
                for (int j = 0; j < c.N; j++) if (Complete(s, j) && (int)s.Tubes[j][0] == c.Seal[i]) { s.Open[i] = true; r.Opened.Add(i); break; }
            }
            // Fırtına Sayacı
            for (int i = 0; i < c.N; i++)
            {
                if (c.Storm[i] == 0) continue;
                if (Complete(s, i)) s.Done[i] = true;
                if (!s.Done[i] && s.Moves >= c.Storm[i]) { s.Failed = true; r.Failed = true; }
            }
            // Şimşek Zinciri: şimşekle yeni tamamlanan tüp komşularındaki kırağıyı, mührü ve kara bulutu tamamen kaldırır.
            if (c.LightningChain)
                for (int i = 0; i < c.N; i++)
                {
                    if (wasComplete[i] || CompleteColour(s, i) != WeatherType.Lightning) continue;
                    foreach (int j in new[] { i - 1, i + 1 })
                    {
                        if (j < 0 || j >= c.N) continue;
                        bool hit = false;
                        if (IsFrost(s, j)) { s.FrostOff[j] = true; s.Iced[j] = false; s.Timer[j] = 0; hit = true; }
                        if (c.Seal[j] >= 0 && !s.Open[j]) { s.Open[j] = true; hit = true; }
                        if (IsDark(s, j)) { s.DarkOff[j] = true; hit = true; }
                        if (hit) r.Struck.Add(j);
                    }
                }
            // Gökkuşağı Doğumu: yan yana bir güneş ve bir yağmur tüpü tamamlanınca (her çift bir kez), en yüksek tamamlanmamış tüpün üstü gökkuşağı olur.
            if (c.RainbowBirth)
                for (int i = 0; i + 1 < c.N; i++)
                {
                    if (s.RainbowPairs[i]) continue;
                    var x = CompleteColour(s, i); var y = CompleteColour(s, i + 1);
                    if (!((x == WeatherType.Sun && y == WeatherType.Rain) || (x == WeatherType.Rain && y == WeatherType.Sun))) continue;
                    s.RainbowPairs[i] = true;
                    int best = -1;
                    for (int k = 0; k < c.N; k++)
                        if (s.Tubes[k].Count > 0 && !Complete(s, k) && (best < 0 || s.Tubes[k].Count > s.Tubes[best].Count)) best = k;
                    if (best >= 0) { var tb = s.Tubes[best]; tb[tb.Count - 1] = WeatherType.Rainbow; r.Rainbow = best; }
                }
            // Jet Akımı: her JetEvery hamlede içerikler bir tüp sağa kayar; tüp yerleri ve rozetleri sabit kalır (Efe'nin kararı).
            if (c.JetEvery > 0 && s.Moves % c.JetEvery == 0)
            {
                var last = s.Tubes[c.N - 1];
                for (int i = c.N - 1; i > 0; i--) s.Tubes[i] = s.Tubes[i - 1];
                s.Tubes[0] = last;
                r.Shifted = true;
                UpdateSeasons(s, r);
            }
            // Hava Durumu Bülteni: her QueueEvery döküm hamlesinde sıradaki hava düşer; oyuncu yerini seçer.
            if (c.HasQueue && s.QueueIndex < c.Queue.Length && s.Moves % c.QueueEvery == 0) { s.Pending = true; r.Dropped = true; }
            // Ortak Gök: bu hamlede tamamlanan tüpler hamleyi yapan oyuncuya yazılır (birlikte kazanılır, sonuçta gösterilir).
            if (c.Players > 1)
            {
                int who = (s.Moves - 1) / TurnMoves % c.Players;
                for (int i = 0; i < c.N; i++) if (!wasComplete[i] && Complete(s, i)) s.Scores[who]++;
            }
            return r;
        }

        // Ortak Gök: her oyuncu sırayla TurnMoves döküm hamlesi yapar; sıra hamle sayısından gelir (Geri Al ile birlikte döner).
        public const int TurnMoves = 3;
        public static int CurrentPlayer(SandboxState s) => s.Config.Players > 1 ? s.Moves / TurnMoves % s.Config.Players : 0;
        public static int TurnMovesLeft(SandboxState s) => TurnMoves - s.Moves % TurnMoves;

        // Köylü Siparişleri: sipariş tamamlanınca sepet boşalır (havalar tahtadan çıkar), sıradaki sipariş gelir.
        private static void Deliver(SandboxState s, SandboxMoveResult r)
        {
            var c = s.Config;
            if (c.Basket < 0 || s.OrderIndex >= c.Orders.Length || s.Tubes[c.Basket].Count < c.Orders[s.OrderIndex].Length) return;
            s.Tubes[c.Basket].Clear(); r.Delivered = s.OrderIndex; s.OrderIndex++;
        }

        public static WeatherType[] CurrentOrder(SandboxState s) => s.OrderIndex < s.Config.Orders.Length ? s.Config.Orders[s.OrderIndex] : null;

        public static bool IsNight(SandboxState s) => s.Config.DayEvery > 0 && (s.Moves / s.Config.DayEvery) % 2 == 1;
        public static int PhaseLeft(SandboxState s) => s.Config.DayEvery - s.Moves % s.Config.DayEvery;

        // Mevsim Takvimi: sıradaki mevsimin rengiyle dolu tüp kilitlenir; bekleyen dolu tüpler zincirleme tamamlanır (Efe'nin kararı).
        private static void UpdateSeasons(SandboxState s, SandboxMoveResult r)
        {
            var c = s.Config;
            if (!c.HasSeasons) return;
            for (bool found = true; found && s.SeasonIndex < c.Seasons.Length;)
            {
                found = false;
                for (int i = 0; i < c.N; i++)
                {
                    if (s.SeasonDone[i] || FullColour(s, i) != c.Seasons[s.SeasonIndex]) continue;
                    s.SeasonDone[i] = true; s.SeasonIndex++; r?.SeasonDone.Add(i); found = true;
                    break;
                }
            }
        }

        // Eğ: tamamlanmamış tüplerde alt ile üst yer değiştirir. Ayrı hamle türü (from = -2), döküm sayacına girmez.
        public static bool CanTilt(SandboxState s)
        {
            if (s.Failed || s.Pending || s.TiltsLeft <= 0) return false;
            for (int i = 0; i < s.Config.N; i++)
            {
                var t = s.Tubes[i];
                if (t.Count < 2 || Complete(s, i)) continue;
                for (int k = 0; k < t.Count / 2; k++) if (t[k] != t[t.Count - 1 - k]) return true;
            }
            return false;
        }

        public static SandboxMoveResult Tilt(SandboxState s)
        {
            if (!CanTilt(s)) return null;
            var r = new SandboxMoveResult { From = -2, To = -2, Tilted = true };
            for (int i = 0; i < s.Config.N; i++)
            {
                var t = s.Tubes[i];
                if (t.Count < 2 || Complete(s, i)) continue;
                t.Reverse(); Settle(t);
            }
            s.TiltsLeft--;
            UpdateSeasons(s, r);
            return r;
        }

        public static WeatherType? NextQueued(SandboxState s) => s.QueueIndex < s.Config.Queue.Length ? s.Config.Queue[s.QueueIndex] : null;

        // Bülten yerleştirmesi: düşen hava yalnızca uyumlu (boş ya da üstü aynı renk), dolu olmayan tüpe konur (Efe'nin kararı).
        public static bool CanPlace(SandboxState s, int i)
        {
            if (!s.Pending || s.Failed || i < 0 || i >= s.Config.N || Locked(s, i) || IsDark(s, i)) return false;
            if (s.Tubes[i].Count >= Cap(s, i)) return false;
            return Compatible((int)s.Config.Queue[s.QueueIndex], TopCode(s, i));
        }

        public static SandboxMoveResult Place(SandboxState s, int i)
        {
            if (!CanPlace(s, i)) return null;
            var w = s.Config.Queue[s.QueueIndex];
            var r = new SandboxMoveResult { From = -1, To = i, Count = 1, Placed = i };
            s.Tubes[i].Add(w); Settle(s.Tubes[i]);
            s.QueueIndex++; s.Pending = false;
            Flow(s, r);
            r.Completed = Complete(s, i);
            return r;
        }

        // Hamle türleri: from >= 0 döküm, from < 0 bülten yerleştirmesi.
        public const int TiltMove = -2;
        public static bool CanApply(SandboxState s, int from, int to) => from == TiltMove ? CanTilt(s) : from < 0 ? CanPlace(s, to) : CanMove(s, from, to) > 0;
        public static SandboxMoveResult Apply(SandboxState s, int from, int to) => from == TiltMove ? Tilt(s) : from < 0 ? Place(s, to) : Move(s, from, to);

        private static IEnumerable<int> Distinct(int a, int b, int c)
        {
            yield return a;
            if (b != a) yield return b;
            if (c != a && c != b) yield return c;
        }

        public static bool Solved(SandboxState s)
        {
            if (s.Failed || s.Pending || s.QueueIndex < s.Config.Queue.Length) return false;
            if (s.Config.HasSeasons && s.SeasonIndex < s.Config.Seasons.Length) return false;
            if (s.Config.HasOrders && s.OrderIndex < s.Config.Orders.Length) return false;
            for (int i = 0; i < s.Config.N; i++) if (s.Tubes[i].Count > 0 && !Complete(s, i)) return false;
            return true;
        }

        public static string Key(SandboxState s)
        {
            var k = new StringBuilder();
            for (int i = 0; i < s.Tubes.Length; i++) { if (i > 0) k.Append(','); foreach (var w in s.Tubes[i]) k.Append(ToCode(w)); }
            k.Append('|');
            foreach (int t in s.Timer) k.Append(t);
            foreach (bool x in s.Iced) k.Append(x ? '1' : '0');
            foreach (bool x in s.Open) k.Append(x ? '1' : '0');
            foreach (bool x in s.Done) k.Append(x ? '1' : '0');
            // Fırtına için hamle sayısı anahtara girmez: BFS bir duruma hep en az hamleyle ilk ulaşır.
            if (s.Config.HasDrip) k.Append('|').Append(s.Moves % s.Config.Every);
            // Bölge 17-20: bütün ek durum anahtara girer (Fırtına'daki "en az hamle" kısayolu kullanılmaz).
            if (s.Config.HasQueue) k.Append("|q").Append(s.QueueIndex).Append(s.Pending ? 'p' : '-').Append(s.Moves % s.Config.QueueEvery);
            if (s.Echoes.Count > 0)
            {
                var pending = new List<string>();
                foreach (var e in s.Echoes) pending.Add(e.From + ">" + e.To + "@" + (e.Due - s.Moves));
                pending.Sort(StringComparer.Ordinal);
                k.Append("|e").Append(string.Join(";", pending));
            }
            // Bölge 21-24: kapasiteler, kalkan engeller, doğan gökkuşağı çiftleri.
            if (s.Config.HasBreath) { k.Append("|c"); foreach (int cap in s.Caps) k.Append(cap); }
            if (s.Config.LightningChain) { k.Append("|z"); foreach (bool x in s.FrostOff) k.Append(x ? '1' : '0'); foreach (bool x in s.DarkOff) k.Append(x ? '1' : '0'); }
            if (s.Config.RainbowBirth) { k.Append("|r"); foreach (bool x in s.RainbowPairs) k.Append(x ? '1' : '0'); }
            // Bölge 25-28: akım ve gün zamanlaması, kalan eğme hakkı, mevsim sırası.
            if (s.Config.JetEvery > 0) k.Append("|j").Append(s.Moves % s.Config.JetEvery);
            if (s.Config.DayEvery > 0) k.Append("|d").Append(s.Moves % (2 * s.Config.DayEvery));
            if (s.Config.Tilts > 0) k.Append("|t").Append(s.TiltsLeft);
            if (s.Config.HasSeasons) { k.Append("|s").Append(s.SeasonIndex); foreach (bool x in s.SeasonDone) k.Append(x ? '1' : '0'); }
            // Bölge 29-31: sipariş ilerlemesi (sepet içeriği tüplerde), tur sırası ve oyuncu sayaçları.
            if (s.Config.HasOrders) k.Append("|o").Append(s.OrderIndex);
            if (s.Config.Players > 1) { k.Append("|p").Append(s.Moves % (TurnMoves * s.Config.Players)); foreach (int x in s.Scores) k.Append(',').Append(x); }
            return k.ToString();
        }

        // BFS: en kısa çözüm. null = çözüm yok; limit aşılırsa da null döner ve exceeded = true olur.
        public static List<(int from, int to)> Solve(SandboxState start, int limit = 200000) => Solve(start, limit, out _);

        public static List<(int from, int to)> Solve(SandboxState start, int limit, out bool exceeded)
        {
            exceeded = false;
            if (Solved(start)) return new List<(int, int)>();
            var states = new List<SandboxState> { start.Clone() };
            var parent = new List<int> { -1 };
            var moves = new List<(int, int)> { (-1, -1) };
            var seen = new HashSet<string> { Key(start) };
            int n = start.Config.N;
            for (int q = 0; q < states.Count; q++)
            {
                var s = states[q];
                // Hamle türleri: döküm, bülten yerleştirmesi (-1) ve Eğ (-2, tek hamle; hedef yok).
                foreach (var (a, b) in Candidates(s, n))
                {
                    if (!CanApply(s, a, b)) continue;
                    var next = s.Clone(); Apply(next, a, b);
                    if (next.Failed) continue;
                    string key = Key(next);
                    if (!seen.Add(key)) continue;
                    states.Add(next); parent.Add(q); moves.Add((a, b));
                    if (Solved(next))
                    {
                        var path = new List<(int, int)>();
                        for (int i = states.Count - 1; i > 0; i = parent[i]) path.Add(moves[i]);
                        path.Reverse();
                        return path;
                    }
                    if (states.Count > limit) { exceeded = true; return null; }
                }
            }
            return null;
        }

        private static IEnumerable<(int, int)> Candidates(SandboxState s, int n)
        {
            if (s.Pending) { for (int b = 0; b < n; b++) yield return (-1, b); yield break; }
            for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) yield return (a, b);
            if (s.TiltsLeft > 0) yield return (TiltMove, TiltMove);
        }
    }
}

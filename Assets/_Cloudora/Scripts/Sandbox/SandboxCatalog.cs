namespace Cloudora.Sandbox
{
    public sealed class SandboxIntroStep
    {
        public int From, To;
        public bool Try;      // denenir ama olmaz: bulut sallanır
        public string Text;
        public SandboxIntroStep(int from, int to, string text, bool attempt = false) { From = from; To = to; Text = text; Try = attempt; }
    }

    public sealed class SandboxRegion
    {
        public string Id, Name, Rule, Start;
        public SandboxLevel Demo;           // null: anlatım animasyonsuz, yalnızca yazı (Karma)
        public SandboxIntroStep[] Steps;
    }

    // Test Alanı'nın 16 bölgesi. Adlar, kural cümleleri ve anlatım adımları Cloudora_v4.5.0_Sunum.html'deki MECHS listesinden.
    public static partial class SandboxCatalog
    {
        public const int LevelsPerRegion = 5;

        public static readonly string[] RegionIds =
        {
            "steam", "dark", "frost", "tornado", "links", "karma", "sand", "prism",
            "drizzle", "well", "seal", "thin", "mirror", "mill", "storm", "drip",
            // Bölge 17+ (Efe'nin 2026-11-28 listesi)
            "pipes", "reaction", "bulletin", "echo",
            "thermo", "rainbow", "lightning", "breath",
            "jet", "tilt", "solstice", "seasons",
            "orders", "live", "coop"
        };

        public const int BaseRegionCount = 16; // HTML'den gelen ilk 16 bölge (SandboxLevelData.Generated.cs)

        public static int RegionCount => RegionIds.Length;
        public static SandboxRegion Region(int index) => Regions[index];
        public static int GeneratedExtraRegions => GeneratedLevelsExtra.Length;

        public static SandboxLevel Level(int region, int level) =>
            region < BaseRegionCount ? GeneratedLevels[region][level] : GeneratedLevelsExtra[region - BaseRegionCount][level];

        // Canlı Hava: Level() havasız temel tahtayı verir; oynanan bölüm seçilen havanın varyantıdır (5 x 4, hepsi çözücüyle doğrulandı).
        public const string LiveId = "live", CoopId = "coop";
        public static SandboxLevel LiveLevel(int level, LiveWeather weather) => GeneratedLiveWeather[(int)weather][level];
        public static int GeneratedLiveVariants => GeneratedLiveWeather[0].Length;

        public static SandboxRegion LiveRegion(LiveWeather weather) => LiveRegions[(int)weather];

        private static readonly SandboxRegion[] LiveRegions =
        {
            new() { Id = LiveId, Name = "Canlı Hava: Güneşli",
                Rule = "Güneşli hava: güneşler buhara döner. Buhar hep en üstte durur; altındakine ulaşmak için önce buharı taşı.",
                Start = "Güneşli havada güneşler buhar oldu. Buhar hep yukarı çıkar.", Demo = Demo("bi/iii/bbb"),
                Steps = new[] { T(2, 0, "Yağmuru buraya koyamazsın: üstte buhar var!"), M(0, 1, "Önce buharı öbür buharlara taşı."), M(2, 0, "Şimdi yağmurlar buluştu. Bitti!") } },
            new() { Id = LiveId, Name = "Canlı Hava: Yağmurlu",
                Rule = "Yağmurlu hava: içinde yağmur olan tüpler damla rozeti alır. Onlardan her seferinde sadece 1 hava alınır.",
                Start = "Yağmurlu havada içinde yağmur olan tüplerde damla rozeti var.", Demo = Demo("baaa/a/bbb", new SandboxProps { Drizzle = new[] { 0, 2 } }),
                Steps = new[] { M(0, 1, "3 güneş var ama sadece 1 tanesi aktı."), M(0, 1, "Bir tane daha."), M(0, 1, "Ve sonuncusu. Güneş tamam!"), M(0, 2, "Yağmur da tamam. Bitti!") } },
            new() { Id = LiveId, Name = "Canlı Hava: Karlı",
                Rule = "Karlı hava: içinde kar olan tüplere kırağı düşer. 3 hamle dokunmazsan donar; bir tüp tamamlayınca buz erir.",
                Start = "Karlı havada kar olan tüplere kırağı düştü. Rozetteki sayı: donmaya kaç hamle kaldı.", Demo = Demo("c/a/a/a/ccc/a", new SandboxProps { Frost = new[] { 0, 4 } }),
                Steps = new[] { M(1, 2, "Kırağılı tüplere dokunmadın. Sayı 2'ye indi."), M(3, 2, "Hâlâ dokunmadın. Sayı 1!"), M(2, 1, "3 hamle oldu: kırağılı tüpler dondu!"),
                    T(0, 4, "Donmuş tüpe dokunulmaz."), M(5, 1, "Güneş tüpü tamamlandı, buz eridi!"), M(0, 4, "Artık karı taşıyabilirsin. Bitti!") } },
            new() { Id = LiveId, Name = "Canlı Hava: Rüzgârlı",
                Rule = "Rüzgârlı hava: çizgiyle bağlı iki tüp birlikte eser. Birinden taşıyınca öbürü de aynı havayı gönderir.",
                Start = "Rüzgârlı havada ilk iki tüp birbirine bağlı.", Demo = Demo("ba/ba/aa/bb", new SandboxProps { Links = new[] { 0, 1 } }),
                Steps = new[] { M(0, 2, "Birinci tüpten güneş taşıdın. Bağlı tüp de güneşini gönderdi!"), M(0, 3, "Yağmurda da aynısı oldu. İki hamlede bitti!") } },
        };

        private static SandboxLevel Demo(string tubes, SandboxProps props = null) =>
            new SandboxLevel { Tubes = tubes.Split('/'), Props = props ?? new SandboxProps() };

        private static SandboxIntroStep M(int a, int b, string text) => new(a, b, text);
        private static SandboxIntroStep T(int a, int b, string text) => new(a, b, text, true);

        private static readonly SandboxRegion[] Regions =
        {
            new() { Id = "steam", Name = "Sıcak Buhar",
                Rule = "Turuncu buhar hep en üstte durur. Altındakine ulaşmak için önce buharı taşı.",
                Start = "Buhar sıcaktır, hep yukarı çıkar.", Demo = Demo("aai/iii/aa"),
                Steps = new[] { T(2, 0, "Güneşi buraya koyamazsın: üstte buhar var!"), M(0, 1, "Önce buharı öbür buhara taşı."), M(2, 0, "Şimdi güneşler buluştu. Tamam!") } },
            new() { Id = "dark", Name = "Kara Bulut",
                Rule = "Kara bulut kapalı bir kutu gibidir: içinden alırsın, içine koyamazsın.",
                Start = "Soldaki koyu bulut kara bulut.", Demo = Demo("ba/aaa/bbb", new SandboxProps { Dark = new[] { 0 } }),
                Steps = new[] { T(1, 0, "Kara buluta bir şey konmaz!"), M(0, 1, "Ama içinden alınır: güneş gitti."), M(0, 2, "Yağmur da gitti. Kara bulut boşaldı.") } },
            new() { Id = "frost", Name = "Kırağı",
                Rule = "Kar taneli buluta 3 hamle dokunmazsan donar. Bir bulut tamamlayınca buz erir.",
                Start = "Rozetteki sayı: donmaya kaç hamle kaldı.", Demo = Demo("b/a/a/a/bbb/a", new SandboxProps { Frost = new[] { 0 } }),
                Steps = new[] { M(1, 2, "Kar taneli buluta dokunmadın. Sayı 2'ye indi."), M(3, 2, "Hâlâ dokunmadın. Sayı 1!"), M(2, 1, "3 hamle oldu: bulut dondu!"),
                    T(0, 4, "Donmuş buluta dokunulmaz."), M(5, 1, "Güneş bulutu tamamlandı, buz eridi!"), M(0, 4, "Artık yağmuru taşıyabilirsin. Bitti!") } },
            new() { Id = "tornado", Name = "Hortum",
                Rule = "Girdaplı buluta bir şey koyunca ya da alınca içi karışır. Hep aynı şekilde karışır.",
                Start = "Soldaki bulutta girdap var.", Demo = Demo("abab/a/abb/", new SandboxProps { Tornado = new[] { 0 } }),
                Steps = new[] { M(0, 2, "Yağmuru aldın, bulut karıştı. Güneşler üste çıktı!"), M(0, 1, "Güneşleri güneşe taşı."), M(2, 0, "Yağmurlar buluştu, tamam!"), M(1, 2, "Güneşler de tamam. Bitti!") } },
            new() { Id = "links", Name = "Çift Yönlü Rüzgâr",
                Rule = "Çizgiyle bağlı iki bulut birlikte eser: birinden taşıyınca öbürü de aynı havayı gönderir.",
                Start = "İlk iki bulut birbirine bağlı.", Demo = Demo("ba/ba/aa/bb", new SandboxProps { Links = new[] { 0, 1 } }),
                Steps = new[] { M(0, 2, "Birinci buluttan güneş taşıdın. Bağlı bulut da güneşini gönderdi!"), M(0, 3, "Yağmurda da aynısı oldu. İki hamlede bitti!") } },
            new() { Id = "karma", Name = "Karma",
                Rule = "Öğrenilenler bir arada: Buhar, Kara Bulut, Kırağı, Hortum ve Bağlı Bulutlar aynı tahtada.",
                Start = "Önceki bölgelerin kuralları burada birlikte geçerli.", Demo = null, Steps = new SandboxIntroStep[0] },
            new() { Id = "sand", Name = "Kum Fırtınası",
                Rule = "Kum ağırdır: her buluta konur ama hemen dibe çöker. Bulutta kumdan başka şey kalmayınca alınır.",
                Start = "Kahverengi bloklar kum.", Demo = Demo("jjb/bbb/aaa/ja/j"),
                Steps = new[] { M(4, 3, "Kumu güneşin üstüne koydun. Kum dibe çöktü, güneş yine üstte!"), M(3, 2, "Güneşi alıp güneş bulutunu tamamla."),
                    M(0, 1, "Yağmuru da yağmura taşı."), M(3, 0, "Bulutta sadece kum kaldı, artık alınır. Kumlar buluştu!") } },
            new() { Id = "prism", Name = "Prizma Damla",
                Rule = "Prizma sihirli bir damladır: ilk değdiği havanın rengini alır.",
                Start = "Elmas desenli bloklar prizma.", Demo = Demo("aaa/bbb/k/k"),
                Steps = new[] { M(2, 0, "Prizmayı güneşlerin üstüne koydun: güneş oldu!"), M(1, 3, "Yağmurları prizmanın üstüne döktün: prizma yağmur oldu!") } },
            new() { Id = "drizzle", Name = "Çisenti Bulutu",
                Rule = "Damla rozetli buluttan her seferinde sadece 1 hava alınır.",
                Start = "Soldaki bulutta damla rozeti var.", Demo = Demo("baaa/a/bbb", new SandboxProps { Drizzle = new[] { 0 } }),
                Steps = new[] { M(0, 1, "3 güneş var ama sadece 1 tanesi aktı."), M(0, 1, "Bir tane daha."), M(0, 1, "Ve sonuncusu. Güneş tamam!"), M(0, 2, "Yağmur da tamam. Bitti!") } },
            new() { Id = "well", Name = "Yağmur Kuyusu",
                Rule = "Kuyuya bir şey konur ama içinden hiçbir şey alınmaz.",
                Start = "Soldaki boş bulut kuyu.", Demo = Demo("/baa/baa/bb", new SandboxProps { Well = new[] { 0 } }),
                Steps = new[] { M(1, 0, "İki güneşi kuyuya koydun."), T(0, 3, "Kuyudan geri alamazsın!"), M(2, 0, "İki güneş daha: kuyu doldu, tamam!"),
                    M(1, 3, "Yağmuru yağmura taşı."), M(2, 3, "Son yağmur da geldi. Bitti!") } },
            new() { Id = "seal", Name = "Mühürlü Bulut",
                Rule = "Kilitli bulut, kilidin üstündeki renkte bir bulut tamamlanınca açılır.",
                Start = "Soldaki bulutun kilidinde güneş var.", Demo = Demo("bbb/aaa/ab/", new SandboxProps { Seal = new[] { new[] { 0, 0 } } }),
                Steps = new[] { T(2, 0, "Kilitli buluta koyamazsın!"), M(2, 3, "Yağmuru boş buluta koy."), M(2, 1, "Güneş bulutu tamamlandı: kilit açıldı!"), M(3, 0, "Artık yağmuru koyabilirsin. Bitti!") } },
            new() { Id = "thin", Name = "İnce Bulut",
                Rule = "İnce bulut sadece 2 hava alır. Geçici park yeridir, sonunda boş kalmalı.",
                Start = "Soldaki bulutun yarısı kapalı: ince bulut.", Demo = Demo("/abb/baaa/b", new SandboxProps { Thin = new[] { 0 } }),
                Steps = new[] { M(1, 0, "İki yağmuru ince buluta park ettin. Doldu!"), T(3, 0, "Üçüncüsü sığmaz!"), M(2, 1, "Güneşleri birleştir: tamam!"),
                    M(0, 2, "Park ettiğin yağmurları geri çıkar."), M(3, 2, "Son yağmur. Bitti!") } },
            new() { Id = "mirror", Name = "Ayna Bulut",
                Rule = "Ayna buluta bir şey girince bulut ters döner: alttaki üste gelir.",
                Start = "Soldaki bulut ayna. En altta bir güneş saklı.", Demo = Demo("ab/b/aaa/bb", new SandboxProps { Mirror = new[] { 0 } }),
                Steps = new[] { M(1, 0, "Aynaya yağmur koydun, bulut ters döndü: saklı güneş üste çıktı!"), M(0, 2, "Güneşi güneşe taşı: tamam!"), M(3, 0, "Yağmurlar da buluştu. Bitti!") } },
            new() { Id = "mill", Name = "Değirmen Bulutu",
                Rule = "Değirmen buluta dokununca en alttaki hava en üste çıkar.",
                Start = "Soldaki bulut değirmen.", Demo = Demo("ba/a/bbb/aa", new SandboxProps { Mill = new[] { 0 } }),
                Steps = new[] { M(1, 0, "Güneş koydun, değirmen döndü: alttaki yağmur üste çıktı!"), M(0, 2, "Yağmuru yağmura taşı: tamam!"), M(3, 0, "Güneşler de buluştu. Bitti!") } },
            new() { Id = "storm", Name = "Fırtına Sayacı",
                Rule = "Şimşek rozetli bulutu, rozetteki hamle bitmeden tamamla. Yetişmezse bölüm biter.",
                Start = "Rozet: 3 hamlen var.", Demo = Demo("aab/bbb/aa", new SandboxProps { Storm = new[] { new[] { 0, 3 } } }),
                Steps = new[] { M(0, 1, "Önce üstteki yağmuru al. 2 hamle kaldı."), M(2, 0, "Güneşleri getir: şimşekli bulut yetişti!") } },
            new() { Id = "drip", Name = "Sağanak",
                Rule = "Yağmur rozetli bulut her 3 hamlede bir, üstündeki havayı çizgiyle bağlı buluta damlatır.",
                Start = "Soldaki bulut, çizgiyle bağlı buluta damlatır.", Demo = Demo("bba/aaa/ccb/c/b/c", new SandboxProps { Drip = new[] { new[] { 0, 1 } }, Every = 3 }),
                Steps = new[] { M(2, 4, "1. hamle. Damlaya 2 hamle var."), M(2, 3, "2. hamle. Damlaya 1 hamle var."),
                    M(5, 3, "3. hamle: damla düştü, güneş bulutu kendi kendine tamamlandı!"), M(4, 0, "Yağmurlar buluştu. Bitti!") } },

            // Bölge 17-20 (Efe'nin 2026-11-28 listesi)
            new() { Id = "pipes", Name = "Birleşik Kaplar",
                Rule = "Boruyla bağlı iki tüpten biri 2 hava yüksek olursa, en alttaki hava borudan alçak tüpün dibine akar.",
                Start = "Alttaki boru iki tüpü bağlar.", Demo = Demo("ab/aa/bbb/a", new SandboxProps { Pipes = new[] { 0, 1 } }),
                Steps = new[] { M(2, 0, "Yağmuru soldaki tüpe döktün. Tüp çok yükseldi: en alttaki güneş borudan yandakine aktı!"), M(2, 0, "Son yağmuru da ekle. Yağmur tamam!"), M(3, 1, "Güneşi güneşlere koy. Bitti!") } },
            new() { Id = "reaction", Name = "Erime Tepkimesi",
                Rule = "Kar, üstü güneş olan tüpe konunca erir ve yağmur olur. Yağmur, üstü ay olan tüpe konunca donar ve kar olur.",
                Start = "Bu bölgede kar ile yağmur birbirine dönüşür.", Demo = Demo("aaa/c/bbb/a", new SandboxProps { Reaction = true }),
                Steps = new[] { T(1, 2, "Kar yağmurun üstüne konmaz!"), M(1, 0, "Karı güneşin üstüne koydun: eridi, yağmur oldu!"), M(0, 2, "Yağmuru yağmurlara taşı."), M(3, 0, "Güneşler de tamam. Bitti!") } },
            new() { Id = "bulletin", Name = "Hava Durumu Bülteni",
                Rule = "Her 3 hamlede bir bültendeki sıradaki hava düşer. Parlayan tüplerden birine dokunup yerini sen seç.",
                Start = "Üstte bülten var: sıradaki havalar orada.", Demo = Demo("ab/ba/a/bb/", new SandboxProps { Queue = "a", QueueEvery = 3 }),
                Steps = new[] { M(0, 3, "1. hamle. Bültenden hava düşmesine 2 hamle var."), M(1, 2, "2. hamle. 1 hamle kaldı."), M(1, 3, "3. hamle: bültenden güneş düştü! Parlayan tüplerden birini seç."),
                    T(-1, 3, "Dolu tüpe konmaz!"), M(-1, 2, "Güneşi güneşlerin yanına koydun."), M(0, 2, "Güneşleri birleştir. Bülten boş, bitti!") } },
            new() { Id = "echo", Name = "Yankı",
                Rule = "Yankı rozetli tüpten yaptığın hamle, 2 hamle sonra kendiliğinden tekrarlanır; yapılamazsa söner.",
                Start = "Soldaki tüpte yankı rozeti var.", Demo = Demo("bbab/b/aaa/cc/cc", new SandboxProps { Echo = new[] { 0 } }),
                Steps = new[] { M(0, 1, "Yankı tüpünden yağmur taşıdın. Bu hamle 2 hamle sonra kendiliğinden tekrarlanacak."), M(0, 2, "Güneşi güneşlere taşı."),
                    M(3, 4, "Karları birleştir. Yankı geldi: yağmurlar kendiliğinden aktı. Bitti!") } },

            // Bölge 21-24 (Efe'nin 2026-11-28 listesi)
            new() { Id = "thermo", Name = "Termometre Bulutu",
                Rule = "Termometreli tüpte güneş karı 2 geçerse kar yağmur olur; kar güneşi 2 geçerse yağmur kar olur.",
                Start = "Rozetteki sayı tüpün sıcaklığı.", Demo = Demo("ca/a/a/bbb/a", new SandboxProps { Thermo = new[] { 0 } }),
                Steps = new[] { M(1, 0, "Güneş koydun: sıcaklık 1 oldu."), M(2, 0, "Sıcaklık 2 oldu: içindeki kar eridi, yağmur oldu!"), M(0, 4, "Güneşleri birleştir."), M(3, 0, "Yağmurlar da tamam. Bitti!") } },
            new() { Id = "rainbow", Name = "Gökkuşağı Doğumu",
                Rule = "Güneş ve yağmur tüpü yan yana dolunca, en dolu tüpün üstü gökkuşağı olur. Gökkuşağı her renge uyar.",
                Start = "Güneşi ve yağmuru yan yana tamamla.", Demo = Demo("aaa/bbb/a/b/cccd", new SandboxProps { RainbowBirth = true }),
                Steps = new[] { M(2, 0, "Güneşler tamam."), M(3, 1, "Yanındaki yağmurlar da tamam: gökkuşağı doğdu, kar tüpünü tamamladı!") } },
            new() { Id = "lightning", Name = "Şimşek Zinciri",
                Rule = "Şimşekle dolan tüp, yanındaki tüplerin kilidini, buzunu ve kara bulutunu siler.",
                Start = "Güneş tüpünde kilit var.", Demo = Demo("fff/aaa/f/a", new SandboxProps { LightningChain = true, Seal = new[] { new[] { 1, 1 } } }),
                Steps = new[] { T(3, 1, "Kilitli tüpe konmaz!"), M(2, 0, "Şimşekleri birleştir: şimşek yanındaki kilidi kırdı!"), M(3, 1, "Artık güneşi koyabilirsin. Bitti!") } },
            new() { Id = "breath", Name = "Nefes Alan Bulut",
                Rule = "Nefes alan tüpe her hava konabilir. Aynı renk konunca 1 büyür (en çok 6), farklı renk konunca 1 küçülür (en az 2).",
                Start = "Rozetteki sayı: tüp kaç hava alıyor.", Demo = Demo("aa/aa/bbb/b", new SandboxProps { Breath = new[] { new[] { 0, 3 } } }),
                Steps = new[] { M(1, 0, "Güneşi güneşe koydun: tüp nefes aldı, 4 oldu ve doldu!"), M(3, 2, "Yağmurlar da tamam. Bitti!") } },

            // Bölge 25-28 (Efe'nin 2026-11-28 listesi)
            new() { Id = "jet", Name = "Jet Akımı",
                Rule = "Her 4 hamlede akım eser: havalar bir sağdaki tüpe kayar, en sağdaki başa döner. Rozetler yerinde kalır.",
                Start = "Bu küçük tahtada akım 2 hamlede bir eser.", Demo = Demo("aaa//bbb/a/b", new SandboxProps { JetEvery = 2 }),
                Steps = new[] { M(3, 0, "Güneşi güneşlere koy. Akıma 1 hamle kaldı."), M(4, 2, "Yağmurlar tamam. Akım esti: bütün havalar bir tüp sağa kaydı! Bitti!") } },
            new() { Id = "tilt", Name = "Eğ",
                Rule = "Eğ düğmesine bas ya da telefonu ters çevir: dolmamış tüplerde alttaki havalar üste gelir. 2 hakkın var.",
                Start = "Eğ düğmesine basabilir ya da telefonu ters çevirebilirsin.", Demo = Demo("abbb/baaa/", new SandboxProps { Tilts = 2 }),
                Steps = new[] { M(SandboxRules.TiltMove, SandboxRules.TiltMove, "Eğdin: tüpler ters döndü, alttakiler üste çıktı!"), M(0, 2, "Güneşi boş tüpe koy."), M(1, 0, "Yağmurlar tamam."), M(2, 1, "Güneşler de tamam. Bitti!") } },
            new() { Id = "solstice", Name = "Gün Dönümü",
                Rule = "Her 5 hamlede gündüz ile gece değişir. Gündüz ay, gece güneş tüpten alınamaz.",
                Start = "Bu küçük tahtada her hamlede gün döner.", Demo = Demo("aae/eee/aa/", new SandboxProps { DayEvery = 1 }),
                Steps = new[] { T(0, 1, "Gündüz ay alınamaz!"), M(2, 3, "Gündüz güneş alınır. Şimdi gece oldu."), M(0, 1, "Gece ay alınır: aylar tamam! Yine gündüz."), M(0, 3, "Güneşler de tamam. Bitti!") } },
            new() { Id = "seasons", Name = "Mevsim Takvimi",
                Rule = "Renkler mevsim sırasıyla biter: sırası gelmemiş renk tüpün son havasını alamaz. Sıra ekranda görünür.",
                Start = "Sıra: önce yağmur, sonra güneş.", Demo = Demo("aaa/bbb/a/b", new SandboxProps { Seasons = "ba" }),
                Steps = new[] { T(2, 0, "Sıra yağmurda: güneş tüpü son havayı almaz!"), M(3, 1, "Yağmur tamam! Sıra güneşe geçti."), M(2, 0, "Güneşler de tamam. Bitti!") } },

            // Bölge 29-31 (Efe'nin 2026-11-28 listesi)
            new() { Id = "orders", Name = "Köylü Siparişleri",
                Rule = "Sepete yalnızca siparişte sıradaki hava konur. Sipariş tamamlanınca sepet boşalır, sıradaki sipariş gelir.",
                Start = "Sağdaki tüp köylünün sepeti. Sipariş panelde yazıyor.", Demo = Demo("aaab/bbba/ab/", new SandboxProps { Basket = 3, Orders = new[] { "ba" } }),
                Steps = new[] { T(1, 3, "Sipariş önce yağmur istiyor: güneş sepete konmaz!"), M(0, 3, "Yağmuru sepete koydun."), M(1, 3, "Sıradaki güneş de kondu: sipariş tamam, sepet boşaldı!"),
                    M(2, 1, "Yağmuru yağmurlara koy."), M(2, 0, "Güneşler de tamam. Bitti!") } },
            new() { Id = LiveId, Name = "Canlı Hava",
                Rule = "Bölgeye girerken havayı sen seç: güneşli, yağmurlu, karlı ya da rüzgârlı. Her hava tahtaya bildiğin bir kural ekler.",
                Start = "Hava seçilince anlatım o havanın kuralını gösterir.", Demo = null, Steps = new SandboxIntroStep[0] },
            new() { Id = CoopId, Name = "Ortak Gök",
                Rule = "2-4 kişi aynı telefonda sırayla oynar. Her oyuncu 3 hamle yapar, sonra telefonu sıradakine verir. Tahtayı birlikte çözersiniz.",
                Start = "Renkli panel sıranın kimde olduğunu gösterir.", Demo = Demo("aab/bba/ab/", new SandboxProps { Players = 2 }),
                Steps = new[] { M(0, 3, "Sıra 1. oyuncuda: 3 hamlesi var. Yağmuru boş tüpe koydu."), M(1, 0, "Güneşleri birleştirdi. 1 hamlesi kaldı."),
                    M(2, 1, "Yağmurları birleştirdi. Sıra 2. oyuncuya geçti: telefonu ona ver!"), M(2, 0, "2. oyuncu güneşleri tamamladı."), M(3, 1, "Yağmurlar da tamam. Birlikte kazandınız!") } },
        };
    }
}

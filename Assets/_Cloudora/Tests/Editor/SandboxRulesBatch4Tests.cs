using System.Linq;
using Cloudora.Editor.Sandbox;
using Cloudora.Sandbox;
using NUnit.Framework;

namespace Cloudora.Tests.Editor
{
    // Test Alanı bölge 29-31: Köylü Siparişleri, Canlı Hava, Ortak Gök.
    public class SandboxRulesBatch4Tests
    {
        private static SandboxState Board(string tubes, SandboxProps props = null) =>
            SandboxRules.Create(new SandboxLevel { Tubes = tubes.Split('/'), Props = props ?? new SandboxProps() });

        private static string Tubes(SandboxState s) => string.Join("/", s.Tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())));

        private static SandboxMoveResult Do(SandboxState s, int a, int b)
        {
            Assert.That(SandboxRules.CanApply(s, a, b), Is.True, $"hamle {a}->{b} yapılabilmeli");
            return SandboxRules.Apply(s, a, b);
        }

        private static void Refused(SandboxState s, int a, int b) => Assert.That(SandboxRules.CanApply(s, a, b), Is.False, $"hamle {a}->{b} yapılamamalı");

        [Test]
        public void OrdersDemo()
        {
            var s = Board("aaab/bbba/ab/", new SandboxProps { Basket = 3, Orders = new[] { "ba" } });
            Refused(s, 1, 3); // sipariş önce yağmur istiyor
            Assert.That(Do(s, 0, 3).Delivered, Is.EqualTo(-1));
            Assert.That(Tubes(s), Is.EqualTo("aaa/bbba/ab/b"));
            var r = Do(s, 1, 3);
            Assert.That(r.Delivered, Is.EqualTo(0), "sipariş tamamlandı");
            Assert.That(Tubes(s), Is.EqualTo("aaa/bbb/ab/"), "sepet boşaldı, havalar tahtadan çıktı");
            Assert.That(s.OrderIndex, Is.EqualTo(1));
            Do(s, 2, 1); Do(s, 2, 0);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void BasketTakesOnlyTheNextOrderedWeatherAndNeverGivesBack()
        {
            var s = Board("abbb/a/", new SandboxProps { Basket = 2, Orders = new[] { "bba", "a" } });
            Assert.That(SandboxRules.CanMove(s, 0, 2), Is.EqualTo(2), "3 yağmurdan yalnızca siparişteki 2'si konur");
            Do(s, 0, 2);
            Refused(s, 2, 1); // sepetten geri alınmaz
            Refused(s, 0, 2); // sırada güneş var, yağmur konmaz
            Do(s, 1, 2);
            Assert.That(s.OrderIndex, Is.EqualTo(1));
            Assert.That(Tubes(s), Is.EqualTo("ab//"));
        }

        [Test]
        public void LevelIsNotSolvedUntilEveryOrderIsDelivered()
        {
            var s = Board("aaaa/bbbb//b", new SandboxProps { Basket = 2, Orders = new[] { "b" } });
            Assert.That(SandboxRules.Complete(s, 0) && SandboxRules.Complete(s, 1), Is.True);
            Assert.That(SandboxRules.Solved(s), Is.False, "sipariş bekliyor");
            Do(s, 3, 2);
            Assert.That(SandboxRules.Solved(s), Is.True);
            var done = Board("ab///b", new SandboxProps { Basket = 2, Orders = new[] { "b" } });
            Do(done, 3, 2);
            Refused(done, 0, 2); // siparişler bitti: sepet kapanır
        }

        [Test]
        public void CoopDemoTurnsAndScores()
        {
            var s = Board("aab/bba/ab/", new SandboxProps { Players = 2 });
            Assert.That(SandboxRules.CurrentPlayer(s), Is.Zero); Assert.That(SandboxRules.TurnMovesLeft(s), Is.EqualTo(3));
            Do(s, 0, 3); Do(s, 1, 0);
            Assert.That(SandboxRules.TurnMovesLeft(s), Is.EqualTo(1));
            Do(s, 2, 1);
            Assert.That(SandboxRules.CurrentPlayer(s), Is.EqualTo(1), "3 hamleden sonra sıra 2. oyuncuda");
            Do(s, 2, 0);
            Assert.That(s.Scores[1], Is.EqualTo(1), "güneşleri 2. oyuncu tamamladı");
            Do(s, 3, 1);
            Assert.That(s.Scores.Take(2), Is.EqualTo(new[] { 0, 2 }));
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void TurnsWrapAroundForFourPlayers()
        {
            var s = Board("ab/ba//", new SandboxProps { Players = 4 });
            for (int m = 0; m < 12; m++) { s.Moves = m; Assert.That(SandboxRules.CurrentPlayer(s), Is.EqualTo(m / 3 % 4)); }
            s.Moves = 12;
            Assert.That(SandboxRules.CurrentPlayer(s), Is.Zero, "4. oyuncudan sonra sıra yine 1. oyuncuda");
        }

        [Test]
        public void KeyAndCloneCarryBatch4State()
        {
            var o = Board("aaab/bbba/ab/", new SandboxProps { Basket = 3, Orders = new[] { "ba", "a" } }); var o2 = o.Clone(); o2.OrderIndex = 1;
            Assert.That(SandboxRules.Key(o), Is.Not.EqualTo(SandboxRules.Key(o2)), "sipariş ilerlemesi anahtarda");
            var c = Board("aab/bba/ab/", new SandboxProps { Players = 2 }); var c2 = c.Clone(); c2.Moves = 3;
            Assert.That(SandboxRules.Key(c), Is.Not.EqualTo(SandboxRules.Key(c2)), "tur sırası anahtarda");
            var c3 = c.Clone(); c3.Scores[0] = 1;
            Assert.That(SandboxRules.Key(c), Is.Not.EqualTo(SandboxRules.Key(c3)), "oyuncu sayaçları anahtarda");
            Assert.That(c.Scores[0], Is.Zero, "kopya bağımsız");
            Assert.That(SandboxRules.Solve(Board("aaab/bbba/ab/", new SandboxProps { Basket = 3, Orders = new[] { "ba" } })), Is.Not.Null);
        }

        [Test]
        public void LiveWeatherAddsTheChosenMechanicToTheSameBoard()
        {
            var plain = new SandboxLevel { Tubes = new[] { "abca", "bcab", "cabc", "", "" }, Props = new SandboxProps() };
            var sunny = SandboxLevelGenerator.WithWeather(plain, LiveWeather.Sunny, null);
            Assert.That(sunny.Tubes, Is.EqualTo(new[] { "bcii", "bcbi", "cbci", "", "" }), "güneşler buhar olur ve en üste çıkar");
            var rainy = SandboxLevelGenerator.WithWeather(plain, LiveWeather.Rainy, null);
            Assert.That(rainy.Tubes, Is.EqualTo(plain.Tubes)); Assert.That(rainy.Props.Drizzle, Is.EqualTo(new[] { 0, 1, 2 }), "içinde yağmur olan tüpler çisenti");
            var snowy = SandboxLevelGenerator.WithWeather(plain, LiveWeather.Snowy, null);
            Assert.That(snowy.Props.Frost, Is.EqualTo(new[] { 0, 1, 2 }), "içinde kar olan tüpler kırağı");
            var windy = SandboxLevelGenerator.WithWeather(plain, LiveWeather.Windy, new[] { 0, 2 });
            Assert.That(windy.Props.Links, Is.EqualTo(new[] { 0, 2 }));
            Assert.That(plain.Props.Drizzle, Is.Null, "temel bölüm değişmez");
        }
    }
}

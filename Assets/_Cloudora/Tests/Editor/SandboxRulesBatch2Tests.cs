using System.Linq;
using Cloudora.Puzzle;
using Cloudora.Sandbox;
using NUnit.Framework;

namespace Cloudora.Tests.Editor
{
    // Test Alanı bölge 21-24: Termometre Bulutu, Gökkuşağı Doğumu, Şimşek Zinciri, Nefes Alan Bulut.
    public class SandboxRulesBatch2Tests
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

        // ---- 21 Termometre Bulutu ----
        [Test]
        public void ThermometerDemo()
        {
            var s = Board("ca/a/a/bbb/a", new SandboxProps { Thermo = new[] { 0 } });
            Do(s, 1, 0);
            Assert.That(SandboxRules.Temperature(s, 0), Is.EqualTo(1));
            var r = Do(s, 2, 0);
            Assert.That(r.Thermo, Does.Contain(0));
            Assert.That(Tubes(s), Is.EqualTo("baaa///bbb/a"), "kar yağmur olmalı");
            Do(s, 0, 4); Do(s, 3, 0);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void ColdThermometerFreezesRain()
        {
            var only = Board("bcc/b/", new SandboxProps { Thermo = new[] { 0 } });
            Assert.That(Tubes(only), Is.EqualTo("bcc/b/"), "başlangıçta dönüşüm olmaz; ilk hamleyle olur");
            var r2 = Do(only, 1, 2);
            Assert.That(r2.Thermo, Does.Contain(0)); Assert.That(Tubes(only), Is.EqualTo("ccc//b"));
        }

        // ---- 22 Gökkuşağı Doğumu ----
        [Test]
        public void RainbowBirthDemo()
        {
            var s = Board("aaa/bbb/a/b/cccd", new SandboxProps { RainbowBirth = true });
            Do(s, 2, 0);
            var r = Do(s, 3, 1);
            Assert.That(r.Rainbow, Is.EqualTo(4));
            Assert.That(Tubes(s), Is.EqualTo("aaaa/bbbb///cccg"));
            Assert.That(SandboxRules.Complete(s, 4), Is.True, "gökkuşağı tamamlamada joker");
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void RainbowIsAJokerWhenPouringAndBornOncePerPair()
        {
            var s = Board("g/c/", new SandboxProps { RainbowBirth = true });
            Assert.That(SandboxRules.CanMove(s, 0, 1), Is.GreaterThan(0), "gökkuşağı her rengin üstüne");
            var t = Board("c/g/", new SandboxProps { RainbowBirth = true });
            Assert.That(SandboxRules.CanMove(t, 0, 1), Is.GreaterThan(0), "her renk gökkuşağının üstüne");
            var once = Board("aaa/bbb/a/b/cdcd/cd", new SandboxProps { RainbowBirth = true });
            Do(once, 2, 0); Do(once, 3, 1);
            Assert.That(once.RainbowPairs[0], Is.True);
            int rainbows = once.Tubes.Sum(x => x.Count(w => w == WeatherType.Rainbow));
            Do(once, 5, 2); // ilgisiz hamle: çift tekrar doğurmaz
            Assert.That(once.Tubes.Sum(x => x.Count(w => w == WeatherType.Rainbow)), Is.EqualTo(rainbows));
        }

        // ---- 23 Şimşek Zinciri ----
        [Test]
        public void LightningChainDemo()
        {
            var s = Board("fff/aaa/f/a", new SandboxProps { LightningChain = true, Seal = new[] { new[] { 1, 1 } } });
            Refused(s, 3, 1);
            var r = Do(s, 2, 0);
            Assert.That(r.Struck, Does.Contain(1)); Assert.That(s.Open[1], Is.True);
            Do(s, 3, 1);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void LightningRemovesFrostAndDarkForGood()
        {
            var s = Board("fff/a/b/f//", new SandboxProps { LightningChain = true, Frost = new[] { 1 }, Dark = new[] { 4 } });
            var r = Do(s, 3, 0);
            Assert.That(r.Struck, Does.Contain(1));
            Assert.That(SandboxRules.IsFrost(s, 1), Is.False, "kırağı tamamen kalkar");
            Assert.That(SandboxRules.IsDark(s, 4), Is.True, "komşu olmayan kara bulut kalır");
            var d = Board("b/f//fff", new SandboxProps { LightningChain = true, Dark = new[] { 2 } });
            Do(d, 1, 3); // şimşek tüpü 3 tamamlanır: komşusu 2 kara bulut
            Assert.That(SandboxRules.IsDark(d, 2), Is.False);
        }

        // ---- 24 Nefes Alan Bulut ----
        [Test]
        public void BreathingCloudDemo()
        {
            var s = Board("aa/aa/bbb/b", new SandboxProps { Breath = new[] { new[] { 0, 3 } } });
            var r = Do(s, 1, 0);
            Assert.That(r.Breathed, Is.EqualTo(0)); Assert.That(r.BreathDelta, Is.EqualTo(1));
            Assert.That(s.Caps[0], Is.EqualTo(4)); Assert.That(SandboxRules.Complete(s, 0), Is.True);
            Do(s, 3, 2);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void BreathingCloudShrinksOnOtherColoursButNeverBelowItsHeight()
        {
            var s = Board("a/b/bb", new SandboxProps { Breath = new[] { new[] { 0, 4 } } });
            var r = Do(s, 1, 0);
            Assert.That(r.BreathDelta, Is.EqualTo(-1)); Assert.That(s.Caps[0], Is.EqualTo(3));
            Assert.That(Tubes(s), Is.EqualTo("ab//bb"));
            var tight = Board("ab/c/", new SandboxProps { Breath = new[] { new[] { 0, 3 } } });
            Refused(tight, 1, 0); // 3-1 = 2 = yükseklik: yer kalmaz
            var max = Board("aaaaa/a/", new SandboxProps { Breath = new[] { new[] { 0, 6 } } });
            Do(max, 1, 0);
            Assert.That(max.Caps[0], Is.EqualTo(6), "en çok 6");
        }

        [Test]
        public void KeyAndCloneCarryBatch2State()
        {
            var a = Board("aa/aa/bbb/b", new SandboxProps { Breath = new[] { new[] { 0, 3 } } });
            var b = a.Clone(); SandboxRules.Apply(a, 1, 0);
            Assert.That(b.Caps[0], Is.EqualTo(3), "kopya bağımsız");
            var c = Board("aa/aa/bbb/b", new SandboxProps { Breath = new[] { new[] { 0, 3 } } }); c.Caps[0] = 5;
            Assert.That(SandboxRules.Key(c), Is.Not.EqualTo(SandboxRules.Key(b)), "kapasite anahtarda");
            var z = Board("fff/aaa/f/a", new SandboxProps { LightningChain = true, Frost = new[] { 1 } }); var z2 = z.Clone(); z2.FrostOff[1] = true;
            Assert.That(SandboxRules.Key(z), Is.Not.EqualTo(SandboxRules.Key(z2)), "kalkan engel anahtarda");
            var g = Board("aaa/bbb/a/b/cccd", new SandboxProps { RainbowBirth = true }); var g2 = g.Clone(); g2.RainbowPairs[0] = true;
            Assert.That(SandboxRules.Key(g), Is.Not.EqualTo(SandboxRules.Key(g2)), "doğan çift anahtarda");
        }
    }
}

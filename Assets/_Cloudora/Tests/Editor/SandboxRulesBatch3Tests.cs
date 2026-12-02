using System.Linq;
using Cloudora.Sandbox;
using NUnit.Framework;

namespace Cloudora.Tests.Editor
{
    // Test Alanı bölge 25-28: Jet Akımı, Eğ, Gün Dönümü, Mevsim Takvimi.
    public class SandboxRulesBatch3Tests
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
        public void JetStreamDemo()
        {
            var s = Board("aaa//bbb/a/b", new SandboxProps { JetEvery = 2 });
            Assert.That(Do(s, 3, 0).Shifted, Is.False);
            var r = Do(s, 4, 2);
            Assert.That(r.Shifted, Is.True);
            Assert.That(Tubes(s), Is.EqualTo("/aaaa//bbbb/"), "içerikler bir sağa kaymalı");
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void JetStreamKeepsSlotsAndBadgesInPlace()
        {
            var s = Board("ab/b//c", new SandboxProps { JetEvery = 1, Well = new[] { 3 } });
            Do(s, 1, 2); // içerik kayar: eski 3 ("c") 0'a, eski 0 ("ab") 1'e
            Assert.That(Tubes(s), Is.EqualTo("c/ab//b"));
            Refused(s, 3, 2); // kuyu yeri 3'te kaldı: içine kayan "b" alınamaz
        }

        [Test]
        public void TiltDemo()
        {
            var s = Board("abbb/baaa/", new SandboxProps { Tilts = 2 });
            var r = Do(s, SandboxRules.TiltMove, SandboxRules.TiltMove);
            Assert.That(r.Tilted, Is.True);
            Assert.That(Tubes(s), Is.EqualTo("bbba/aaab/"));
            Assert.That(s.TiltsLeft, Is.EqualTo(1)); Assert.That(s.Moves, Is.Zero, "eğme döküm sayacına girmez");
            Do(s, 0, 2); Do(s, 1, 0); Do(s, 2, 1);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void TiltsRunOutAndSkipCompletedTubes()
        {
            var s = Board("aaaa/ab/", new SandboxProps { Tilts = 1 });
            Do(s, SandboxRules.TiltMove, SandboxRules.TiltMove);
            Assert.That(Tubes(s), Is.EqualTo("aaaa/ba/"), "tamamlanmış tüp dönmez");
            Refused(s, SandboxRules.TiltMove, SandboxRules.TiltMove);
            var none = Board("ab/", new SandboxProps());
            Refused(none, SandboxRules.TiltMove, SandboxRules.TiltMove);
        }

        [Test]
        public void SolsticeDemo()
        {
            var s = Board("aae/eee/aa/", new SandboxProps { DayEvery = 1 });
            Refused(s, 0, 1); // gündüz ay alınamaz
            Do(s, 2, 3);
            Assert.That(SandboxRules.IsNight(s), Is.True);
            Refused(s, 3, 0); // gece güneş alınamaz
            Do(s, 0, 1);
            Assert.That(SandboxRules.IsNight(s), Is.False);
            Do(s, 0, 3);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void SeasonCalendarDemo()
        {
            var s = Board("aaa/bbb/a/b", new SandboxProps { Seasons = "ba" });
            Refused(s, 2, 0); // sıra yağmurda: güneş tüpü son havayı almaz
            var r = Do(s, 3, 1);
            Assert.That(r.SeasonDone, Is.EqualTo(new[] { 1 }));
            var g = Do(s, 2, 0);
            Assert.That(g.SeasonDone, Is.EqualTo(new[] { 0 }));
            Assert.That(SandboxRules.Solved(s), Is.True);
            // Sırası gelmemiş renk kısmen dökülebilir: tüp son havada bekler.
            var part = Board("aa/bbb/aa/b", new SandboxProps { Seasons = "ba" });
            Assert.That(SandboxRules.CanMove(part, 2, 0), Is.EqualTo(1), "2 güneşten yalnızca 1'i konur, tüp 3'te bekler");
        }

        [Test]
        public void KeyAndCloneCarryBatch3State()
        {
            var t = Board("abbb/baaa/", new SandboxProps { Tilts = 2 }); var t2 = t.Clone(); SandboxRules.Apply(t2, SandboxRules.TiltMove, SandboxRules.TiltMove);
            Assert.That(t.TiltsLeft, Is.EqualTo(2), "kopya bağımsız");
            var t3 = t.Clone(); t3.TiltsLeft = 1;
            Assert.That(SandboxRules.Key(t), Is.Not.EqualTo(SandboxRules.Key(t3)), "kalan hak anahtarda");
            var m = Board("aaa/bbb/a/b", new SandboxProps { Seasons = "ba" }); var m2 = m.Clone(); m2.SeasonIndex = 1;
            Assert.That(SandboxRules.Key(m), Is.Not.EqualTo(SandboxRules.Key(m2)), "mevsim anahtarda");
            var d = Board("aae/eee/aa/", new SandboxProps { DayEvery = 5 }); var d2 = d.Clone(); d2.Moves = 5;
            Assert.That(SandboxRules.Key(d), Is.Not.EqualTo(SandboxRules.Key(d2)), "gün evresi anahtarda");
            var j = Board("aaa//bbb/a/b", new SandboxProps { JetEvery = 4 }); var j2 = j.Clone(); j2.Moves = 1;
            Assert.That(SandboxRules.Key(j), Is.Not.EqualTo(SandboxRules.Key(j2)), "akım zamanlaması anahtarda");
            Assert.That(SandboxRules.Solve(Board("abbb/baaa/", new SandboxProps { Tilts = 2 })), Is.Not.Null);
        }
    }
}

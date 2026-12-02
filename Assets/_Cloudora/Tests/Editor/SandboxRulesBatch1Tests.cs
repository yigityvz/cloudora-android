using System.Linq;
using Cloudora.Puzzle;
using Cloudora.Sandbox;
using NUnit.Framework;

namespace Cloudora.Tests.Editor
{
    // Test Alanı bölge 17-20: Birleşik Kaplar, Erime Tepkimesi, Hava Durumu Bülteni, Yankı.
    public class SandboxRulesBatch1Tests
    {
        private static SandboxState Board(string tubes, SandboxProps props = null) =>
            SandboxRules.Create(new SandboxLevel { Tubes = tubes.Split('/'), Props = props ?? new SandboxProps() });

        private static string Tubes(SandboxState s) => string.Join("/", s.Tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())));

        private static SandboxMoveResult Do(SandboxState s, int a, int b)
        {
            Assert.That(SandboxRules.CanApply(s, a, b), Is.True, $"hamle {a}->{b} yapılabilmeli");
            var r = SandboxRules.Apply(s, a, b);
            Assert.That(r, Is.Not.Null);
            return r;
        }

        private static void Refused(SandboxState s, int a, int b) => Assert.That(SandboxRules.CanApply(s, a, b), Is.False, $"hamle {a}->{b} yapılamamalı");

        // ---- 17 Birleşik Kaplar ----
        [Test]
        public void ConnectedVesselsDemo()
        {
            var s = Board("ab/aa/bbb/a", new SandboxProps { Pipes = new[] { 0, 1 } });
            var r = Do(s, 2, 0);
            Assert.That(r.Flows.Count, Is.EqualTo(1));
            Assert.That(Tubes(s), Is.EqualTo("bbb/aaa/b/a"), "alttaki güneş boruyla yandakinin dibine akmalı");
            Do(s, 2, 0); Do(s, 3, 1);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void PipesFlowBothWays()
        {
            var s = Board("ab/abbb/c/", new SandboxProps { Pipes = new[] { 0, 1 } });
            var r = Do(s, 2, 3); // ilgisiz hamle; 1 (4) - 0 (2) = 2: 1'in dibi 0'ın dibine akar
            Assert.That(r.Flows.Count, Is.EqualTo(1));
            Assert.That(Tubes(s), Is.EqualTo("aab/bbb//c"));
        }

        [Test]
        public void PipeFlowsFromTheHigherSideUntilBalanced()
        {
            var s = Board("aaab/cb//", new SandboxProps { Pipes = new[] { 1, 0 } });
            var r = Do(s, 1, 2); // 1 boşalınca 0 (4) - 1 (1) = 3 >= 2: 0'ın dibi 1'in dibine
            Assert.That(r.Flows, Is.Not.Empty);
            Assert.That(s.Tubes[0].Count - s.Tubes[1].Count, Is.LessThan(2));
            Assert.That(s.Tubes[1].Count, Is.LessThanOrEqualTo(SandboxRules.Capacity));
        }

        // ---- 18 Erime Tepkimesi ----
        [Test]
        public void MeltingReactionDemo()
        {
            var s = Board("aaa/c/bbb/a", new SandboxProps { Reaction = true });
            Refused(s, 1, 2);
            var r = Do(s, 1, 0);
            Assert.That(r.Reacted, Is.True);
            Assert.That(Tubes(s), Is.EqualTo("aaab//bbb/a"), "kar güneşin üstünde yağmur olmalı");
            Do(s, 0, 2); Do(s, 3, 0);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void RainFreezesOnMoonAndOtherMismatchesStayIllegal()
        {
            var s = Board("ee/bb/aa/c", new SandboxProps { Reaction = true });
            var r = Do(s, 1, 0);
            Assert.That(r.Reacted, Is.True);
            Assert.That(Tubes(s), Is.EqualTo("eecc//aa/c"));
            Refused(Board("ee/c", new SandboxProps { Reaction = true }), 1, 0); // kar ay üstüne: tepkime yok
            var off = Board("aa/c", new SandboxProps());
            Refused(off, 1, 0);
        }

        // ---- 19 Hava Durumu Bülteni ----
        [Test]
        public void BulletinDemo()
        {
            var s = Board("ab/ba/a/bb/", new SandboxProps { Queue = "a", QueueEvery = 3 });
            Do(s, 0, 3); Do(s, 1, 2);
            var drop = Do(s, 1, 3);
            Assert.That(drop.Dropped, Is.True); Assert.That(s.Pending, Is.True);
            Refused(s, 0, 2); // düşen hava yerleşmeden döküm yok
            Refused(s, -1, 3); // dolu tüpe konmaz
            var place = Do(s, -1, 2);
            Assert.That(place.Placed, Is.EqualTo(2)); Assert.That(s.Pending, Is.False);
            Assert.That(s.Moves, Is.EqualTo(3), "yerleştirme sayaca girmez");
            Do(s, 0, 2);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void BulletinIsNotWonWhileBlocksAreWaiting()
        {
            var s = Board("aaaa/bbbb/", new SandboxProps { Queue = "c", QueueEvery = 3 });
            Assert.That(SandboxRules.Solved(s), Is.False, "kuyruk boşalmadan kazanılmaz");
            var placed = Board("aaa/bbb/", new SandboxProps { Queue = "a", QueueEvery = 1 });
            Do(placed, 1, 2); Assert.That(placed.Pending, Is.True);
            Refused(placed, -1, 2); Do(placed, -1, 0);
        }

        // ---- 20 Yankı ----
        [Test]
        public void EchoDemo()
        {
            var s = Board("bbab/b/aaa/cc/cc", new SandboxProps { Echo = new[] { 0 } });
            Do(s, 0, 1);
            Assert.That(s.Echoes.Count, Is.EqualTo(1));
            Do(s, 0, 2);
            var r = Do(s, 3, 4);
            Assert.That(r.Echoed.Count, Is.EqualTo(1));
            Assert.That(Tubes(s), Is.EqualTo("/bbbb/aaaa//cccc"));
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void EchoFizzlesWhenIllegalAndNeverEchoesItself()
        {
            var s = Board("bba/aaa/cc/c/", new SandboxProps { Echo = new[] { 0 } });
            Do(s, 0, 1);              // 0'dan güneş: yankı 2 hamle sonra (0->1)
            Do(s, 3, 2); Do(s, 2, 4); // yankı zamanı: 0'ın üstü yağmur, 1 dolu: söner
            Assert.That(s.Echoes, Is.Empty);
            Assert.That(Tubes(s), Is.EqualTo("bb/aaaa///ccc"));

            // Tamamlanmış tüp kilitli olduğu için hedef tamamlanmadan boşaltılır (2026-11-28 denetimi).
            var chain = Board("bbb/cb/cc/", new SandboxProps { Echo = new[] { 0 } });
            Do(chain, 0, 1); Do(chain, 1, 3); var r = Do(chain, 1, 2);
            Assert.That(r.Echoed.Count, Is.EqualTo(1), "yankı geldi");
            Assert.That(chain.Echoes, Is.Empty, "yankı yeni yankı doğurmaz");
        }

        // ---- Ortak: durum anahtarı ve Geri Al ----
        [Test]
        public void KeyAndCloneCarryTheExtraState()
        {
            var a = Board("bbab/b/aaa/cc/cc", new SandboxProps { Echo = new[] { 0 } });
            var b = a.Clone();
            SandboxRules.Apply(a, 0, 1);
            Assert.That(b.Echoes, Is.Empty, "kopya bağımsız olmalı");
            var c = a.Clone();
            Assert.That(c.Echoes.Count, Is.EqualTo(1));
            Assert.That(SandboxRules.Key(a), Is.EqualTo(SandboxRules.Key(c)));
            var noEcho = Board("bbab/b/aaa/cc/cc"); SandboxRules.Apply(noEcho, 0, 1);
            Assert.That(SandboxRules.Key(a), Is.Not.EqualTo(SandboxRules.Key(noEcho)), "bekleyen yankı anahtarda olmalı");

            var q1 = Board("ab/ba/a/bb/", new SandboxProps { Queue = "a", QueueEvery = 3 });
            var q2 = q1.Clone(); q2.QueueIndex = 1;
            Assert.That(SandboxRules.Key(q1), Is.Not.EqualTo(SandboxRules.Key(q2)), "bülten sırası anahtarda olmalı");
            q2 = q1.Clone(); q2.Pending = true;
            Assert.That(SandboxRules.Key(q1), Is.Not.EqualTo(SandboxRules.Key(q2)), "bekleyen bülten anahtarda olmalı");
        }

        [Test]
        public void SolverHandlesPlacementsAndEchoes()
        {
            var bulletin = Board("ab/ba/a/bb/", new SandboxProps { Queue = "a", QueueEvery = 3 });
            var sol = SandboxRules.Solve(bulletin);
            Assert.That(sol, Is.Not.Null);
            Assert.That(sol.Any(m => m.from < 0), Is.True, "çözüm yerleştirme içermeli");
            var sim = bulletin.Clone(); foreach (var (f, t) in sol) Assert.That(SandboxRules.Apply(sim, f, t), Is.Not.Null);
            Assert.That(SandboxRules.Solved(sim), Is.True);
            Assert.That(SandboxRules.Solve(Board("bbab/b/aaa/cc/cc", new SandboxProps { Echo = new[] { 0 } })).Count, Is.EqualTo(3));
        }
    }
}

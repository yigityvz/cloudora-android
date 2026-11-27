using System.Linq;
using Cloudora.Puzzle;
using Cloudora.Sandbox;
using NUnit.Framework;

namespace Cloudora.Tests.Editor
{
    // Test Alanı kuralları: Cloudora_v4.5.0_Sunum.html içindeki anlatımların her adımı birebir.
    public class SandboxRulesTests
    {
        private static SandboxState Board(string tubes, SandboxProps props = null) =>
            SandboxRules.Create(new SandboxLevel { Tubes = tubes.Split('/'), Props = props ?? new SandboxProps() });

        private static void Move(SandboxState s, int a, int b)
        {
            Assert.That(SandboxRules.CanMove(s, a, b), Is.GreaterThan(0), $"hamle {a + 1}->{b + 1} yapılabilmeli");
            Assert.That(SandboxRules.Move(s, a, b), Is.Not.Null);
        }

        private static void Refused(SandboxState s, int a, int b) =>
            Assert.That(SandboxRules.CanMove(s, a, b), Is.Zero, $"hamle {a + 1}->{b + 1} yapılamamalı");

        private static WeatherType Top(SandboxState s, int i) => s.Tubes[i][s.Tubes[i].Count - 1];

        [Test]
        public void SteamStaysOnTop()
        {
            var s = Board("aai/iii/aa");
            Refused(s, 2, 0);
            Move(s, 0, 1);
            Move(s, 2, 0);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void DarkCloudGivesButNeverTakes()
        {
            var s = Board("ba/aaa/bbb", new SandboxProps { Dark = new[] { 0 } });
            Refused(s, 1, 0);
            Move(s, 0, 1);
            Move(s, 0, 2);
            Assert.That(s.Tubes[0], Is.Empty);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void FrostFreezesAfterThreeUntouchedMovesAndThawsOnCompletion()
        {
            var s = Board("b/a/a/a/bbb/a", new SandboxProps { Frost = new[] { 0 } });
            Move(s, 1, 2); Assert.That(SandboxRules.FrostLimit - s.Timer[0], Is.EqualTo(2));
            Move(s, 3, 2); Assert.That(SandboxRules.FrostLimit - s.Timer[0], Is.EqualTo(1));
            var frozen = SandboxRules.Move(s, 2, 1);
            Assert.That(frozen.Iced, Does.Contain(0)); Assert.That(s.Iced[0], Is.True);
            Refused(s, 0, 4);
            var thaw = SandboxRules.Move(s, 5, 1);
            Assert.That(thaw.Completed, Is.True); Assert.That(thaw.Thawed, Does.Contain(0)); Assert.That(s.Iced[0], Is.False);
            Move(s, 0, 4);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void TornadoShufflesTheSameWayEveryTime()
        {
            var s = Board("abab/a/abb/", new SandboxProps { Tornado = new[] { 0 } });
            var r = SandboxRules.Move(s, 0, 2);
            Assert.That(r.Shuffled, Does.Contain(0));
            Assert.That(Top(s, 0), Is.EqualTo(WeatherType.Sun), "güneşler üste çıkmalı");
            var again = Board("abab/a/abb/", new SandboxProps { Tornado = new[] { 0 } });
            SandboxRules.Move(again, 0, 2);
            Assert.That(again.Tubes[0], Is.EqualTo(s.Tubes[0]));
            Move(s, 0, 1); Move(s, 2, 0); Move(s, 1, 2);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void LinkedCloudsSendTheSameWeatherTogether()
        {
            var s = Board("ba/ba/aa/bb", new SandboxProps { Links = new[] { 0, 1 } });
            var r = SandboxRules.Move(s, 0, 2);
            Assert.That(r.Linked, Is.EqualTo(1)); Assert.That(r.LinkedCount, Is.EqualTo(1));
            Move(s, 0, 3);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void SandSinksAndLeavesOnlyWhenAlone()
        {
            var s = Board("jjb/bbb/aaa/ja/j");
            Move(s, 4, 3);
            Assert.That(Top(s, 3), Is.EqualTo(WeatherType.Sun), "kum dibe çökmeli");
            Move(s, 3, 2); Move(s, 0, 1); Move(s, 3, 0);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void PrismTakesTheColourItFirstTouches()
        {
            var s = Board("aaa/bbb/k/k");
            Move(s, 2, 0);
            Assert.That(s.Tubes[0].All(x => x == WeatherType.Sun), Is.True);
            Move(s, 1, 3);
            Assert.That(s.Tubes[3].All(x => x == WeatherType.Rain), Is.True);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void DrizzlePoursOneAtATime()
        {
            var s = Board("baaa/a/bbb", new SandboxProps { Drizzle = new[] { 0 } });
            for (int i = 0; i < 3; i++) Assert.That(SandboxRules.Move(s, 0, 1).Count, Is.EqualTo(1));
            Move(s, 0, 2);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void WellTakesButNeverGives()
        {
            var s = Board("/baa/baa/bb", new SandboxProps { Well = new[] { 0 } });
            Move(s, 1, 0); Refused(s, 0, 3); Move(s, 2, 0); Move(s, 1, 3); Move(s, 2, 3);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void SealOpensWhenItsColourIsCompleted()
        {
            var s = Board("bbb/aaa/ab/", new SandboxProps { Seal = new[] { new[] { 0, 0 } } });
            Refused(s, 2, 0);
            Move(s, 2, 3);
            var r = SandboxRules.Move(s, 2, 1);
            Assert.That(r.Opened, Does.Contain(0));
            Move(s, 3, 0);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void ThinCloudHoldsTwoAndMustEndEmpty()
        {
            var s = Board("/abb/baaa/b", new SandboxProps { Thin = new[] { 0 } });
            Move(s, 1, 0); Refused(s, 3, 0); Move(s, 2, 1); Move(s, 0, 2); Move(s, 3, 2);
            Assert.That(s.Tubes[0], Is.Empty);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void MirrorTurnsTheCloudUpsideDown()
        {
            var s = Board("ab/b/aaa/bb", new SandboxProps { Mirror = new[] { 0 } });
            var r = SandboxRules.Move(s, 1, 0);
            Assert.That(r.Mirrored, Is.True); Assert.That(Top(s, 0), Is.EqualTo(WeatherType.Sun));
            Move(s, 0, 2); Move(s, 3, 0);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void MillLiftsTheBottomWeatherToTheTop()
        {
            var s = Board("ba/a/bbb/aa", new SandboxProps { Mill = new[] { 0 } });
            var r = SandboxRules.Move(s, 1, 0);
            Assert.That(r.Milled, Does.Contain(0)); Assert.That(Top(s, 0), Is.EqualTo(WeatherType.Rain));
            Move(s, 0, 2); Move(s, 3, 0);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void StormCounterMustBeBeatenInTime()
        {
            var s = Board("aab/bbb/aa", new SandboxProps { Storm = new[] { new[] { 0, 3 } } });
            Move(s, 0, 1); Move(s, 2, 0);
            Assert.That(s.Failed, Is.False); Assert.That(SandboxRules.Solved(s), Is.True);

            var late = Board("aab/bbb/aa/", new SandboxProps { Storm = new[] { new[] { 0, 2 } } });
            SandboxRules.Move(late, 0, 3); var r = SandboxRules.Move(late, 3, 1);
            Assert.That(r.Failed, Is.True); Assert.That(late.Failed, Is.True);
            Assert.That(SandboxRules.CanMove(late, 2, 0), Is.Zero, "başarısız tahtada hamle olmaz");
        }

        [Test]
        public void DownpourDripsEveryThirdMove()
        {
            var s = Board("bba/aaa/ccb/c/b/c", new SandboxProps { Drip = new[] { new[] { 0, 1 } }, Every = 3 });
            Assert.That(SandboxRules.Move(s, 2, 4).Dripped, Is.Empty);
            Assert.That(SandboxRules.Move(s, 2, 3).Dripped, Is.Empty);
            var r = SandboxRules.Move(s, 5, 3);
            Assert.That(r.Dripped, Does.Contain(0)); Assert.That(SandboxRules.Complete(s, 1), Is.True);
            Move(s, 4, 0);
            Assert.That(SandboxRules.Solved(s), Is.True);
        }

        [Test]
        public void SolverFindsShortestSolutionsAndRejectsDeadBoards()
        {
            var steam = Board("aai/iii/aa");
            Assert.That(SandboxRules.Solve(steam).Count, Is.EqualTo(2));
            Assert.That(steam.Moves, Is.Zero, "çözücü başlangıç durumunu değiştirmemeli");
            Assert.That(SandboxRules.Solve(Board("ab/ba")), Is.Null);
        }

        [Test]
        public void CloneIsIndependent()
        {
            var s = Board("ba/ba/aa/bb", new SandboxProps { Frost = new[] { 3 } });
            var copy = s.Clone();
            SandboxRules.Move(copy, 0, 2);
            Assert.That(s.Tubes[0].Count, Is.EqualTo(2)); Assert.That(s.Moves, Is.Zero);
            Assert.That(SandboxRules.Key(s), Is.Not.EqualTo(SandboxRules.Key(copy)));
        }
    }
}

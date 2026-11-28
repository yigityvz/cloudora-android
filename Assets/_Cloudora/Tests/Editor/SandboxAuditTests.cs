using System.Linq;
using Cloudora.Puzzle;
using Cloudora.Sandbox;
using NUnit.Framework;

namespace Cloudora.Tests.Editor
{
    // Oynanış denetimi kararları (Efe, 2026-11-28): tamamlanmış tüp kilitli; prizma hep en üstte başlar.
    public class SandboxAuditTests
    {
        private static SandboxState Board(string tubes, SandboxProps props = null) =>
            SandboxRules.Create(new SandboxLevel { Tubes = tubes.Split('/'), Props = props ?? new SandboxProps() });

        [Test]
        public void CompletedTubesGiveNothing()
        {
            var s = Board("aaaa/b/");
            Assert.That(SandboxRules.CanMove(s, 0, 2), Is.Zero, "oyuncu tamamlanmış tüpten alamaz");

            var pipe = Board("aaaa//c/", new SandboxProps { Pipes = new[] { 0, 1 } });
            SandboxRules.Move(pipe, 2, 1);
            Assert.That(pipe.Tubes[0].Count, Is.EqualTo(4), "boru tamamlanmış tüpten akıtmaz");

            var link = Board("b/aaaa/aa/", new SandboxProps { Links = new[] { 1, 2 } });
            Assert.That(SandboxRules.CanMove(link, 2, 3), Is.GreaterThan(0));
            var r = SandboxRules.Move(link, 2, 3);
            Assert.That(r.Linked, Is.EqualTo(-1), "bağlı tamamlanmış tüp hava göndermez");

            var drip = Board("aaaa/aa/b/", new SandboxProps { Drip = new[] { new[] { 0, 1 } }, Every = 1 });
            var d = SandboxRules.Move(drip, 2, 3);
            Assert.That(d.Dripped, Is.Empty, "tamamlanmış tüp damlatmaz");
        }

        [Test]
        public void PrismLevelsStartWithPrismsOnTop()
        {
            int region = System.Array.IndexOf(SandboxCatalog.RegionIds, "prism");
            for (int l = 0; l < SandboxCatalog.LevelsPerRegion; l++)
                foreach (var tube in SandboxCatalog.Level(region, l).Tubes)
                {
                    int first = tube.IndexOf('k');
                    if (first >= 0) Assert.That(tube.Substring(first).All(c => c == 'k'), Is.True, $"prizma {l + 1}: '{tube}' prizma en üstte olmalı");
                }
        }
    }
}

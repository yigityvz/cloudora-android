using System.Linq;
using Cloudora.Editor.Sandbox;
using Cloudora.Puzzle;
using Cloudora.Sandbox;
using NUnit.Framework;

namespace Cloudora.Tests.Editor
{
    public class SandboxLevelTests
    {
        [Test]
        public void RegionsWithFiveLevelsEach()
        {
            Assert.That(SandboxCatalog.BaseRegionCount, Is.EqualTo(16));
            Assert.That(SandboxCatalog.RegionCount, Is.EqualTo(28), "16 HTML bölgesi + bölge 17-28");
            for (int r = 0; r < SandboxCatalog.RegionCount; r++)
            {
                Assert.That(SandboxCatalog.Region(r).Id, Is.EqualTo(SandboxCatalog.RegionIds[r]));
                for (int l = 0; l < SandboxCatalog.LevelsPerRegion; l++) Assert.That(SandboxCatalog.Level(r, l), Is.Not.Null);
            }
        }

        [Test]
        public void EveryLevelIsSolvableInItsRecordedMovesAndUsesItsMechanic()
        {
            for (int r = 0; r < SandboxCatalog.RegionCount; r++)
            for (int l = 0; l < SandboxCatalog.LevelsPerRegion; l++)
            {
                string name = $"{SandboxCatalog.RegionIds[r]} {l + 1}";
                var level = SandboxCatalog.Level(r, l);
                var s = SandboxRules.Create(level);
                Assert.That(Enumerable.Range(0, s.Config.N).Any(i => SandboxRules.Complete(s, i)), Is.False, name + ": başlangıçta tamamlanmış tüp olmamalı");
                Assert.That(string.Join("/", s.Tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray()))), Is.EqualTo(string.Join("/", level.Tubes)), name + ": veri yerleşmiş dizilimle yazılmalı");
                var sol = SandboxRules.Solve(s, 250000);
                Assert.That(sol, Is.Not.Null, name + ": çözülebilir olmalı");
                Assert.That(sol.Count, Is.EqualTo(level.Solution), name + ": kayıtlı en kısa çözüm");
                var special = SandboxLevelGenerator.SpecialTubes(level.Props);
                // HTML üreticisinin kuralı (ilk 16 bölge); bölge 17+ için NewMechanicsMatterInEveryLevel kontrol eder.
                if (r < SandboxCatalog.BaseRegionCount && special.Count > 0) Assert.That(sol.Any(m => special.Contains(m.from) || special.Contains(m.to)), Is.True, name + ": mekanik çözümde devrede olmalı");
                var sim = s.Clone(); bool dripped = false;
                foreach (var (a, b) in sol) { var res = SandboxRules.Apply(sim, a, b); Assert.That(res, Is.Not.Null); dripped |= res.Dripped.Count > 0; }
                Assert.That(SandboxRules.Solved(sim), Is.True, name);
                if (SandboxCatalog.RegionIds[r] == "drip") Assert.That(dripped, Is.True, name + ": sağanak çözümde damlamalı");
            }
        }

        [Test]
        public void LevelsGetHarderWithinEachRegion()
        {
            int[] tubes = { 5, 5, 6, 7, 7 };
            for (int r = 0; r < SandboxCatalog.BaseRegionCount; r++)
            {
                var levels = Enumerable.Range(0, 5).Select(l => SandboxCatalog.Level(r, l)).ToArray();
                for (int l = 0; l < 5; l++) Assert.That(levels[l].Tubes.Length, Is.EqualTo(tubes[l]), $"{SandboxCatalog.RegionIds[r]} {l + 1}: tüp sayısı");
                Assert.That(levels[1].Solution, Is.GreaterThanOrEqualTo(levels[0].Solution));
                Assert.That(levels[4].Solution, Is.GreaterThanOrEqualTo(levels[3].Solution));
            }
        }

        [Test]
        public void SpecialWeatherAppearsOnlyWhereItIsTaught()
        {
            for (int r = 0; r < SandboxCatalog.RegionCount; r++)
            {
                string id = SandboxCatalog.RegionIds[r];
                for (int l = 0; l < 5; l++)
                {
                    string all = string.Concat(SandboxCatalog.Level(r, l).Tubes);
                    Assert.That(all.Contains('j'), Is.EqualTo(id == "sand"), $"{id} {l + 1}: kum");
                    Assert.That(all.Contains('k'), Is.EqualTo(id == "prism"), $"{id} {l + 1}: prizma");
                    if (id != "steam" && id != "karma") Assert.That(all.Contains('i'), Is.False, $"{id} {l + 1}: buhar");
                }
            }
        }

        [Test]
        public void IntroStepsMatchTheRules()
        {
            for (int r = 0; r < SandboxCatalog.RegionCount; r++)
            {
                var region = SandboxCatalog.Region(r);
                Assert.That(region.Name, Is.Not.Empty); Assert.That(region.Rule, Is.Not.Empty);
                if (region.Demo == null) { Assert.That(region.Id, Is.EqualTo("karma")); continue; }
                var s = SandboxRules.Create(region.Demo);
                foreach (var step in region.Steps)
                {
                    bool ok = SandboxRules.CanApply(s, step.From, step.To);
                    if (step.Try) Assert.That(ok, Is.False, $"{region.Id}: '{step.Text}' yapılamamalı");
                    else { Assert.That(ok, Is.True, $"{region.Id}: '{step.Text}' yapılabilmeli"); SandboxRules.Apply(s, step.From, step.To); }
                }
                Assert.That(SandboxRules.Solved(s), Is.True, region.Id + ": anlatım çözümle bitmeli");
            }
        }

        [Test]
        public void NewMechanicsMatterInEveryLevel()
        {
            for (int r = SandboxCatalog.BaseRegionCount; r < SandboxCatalog.RegionCount; r++)
            for (int l = 0; l < SandboxCatalog.LevelsPerRegion; l++)
            {
                var level = SandboxCatalog.Level(r, l);
                var sol = SandboxRules.Solve(SandboxRules.Create(level), 250000);
                Assert.That(sol, Is.Not.Null);
                Assert.That(SandboxLevelGenerator.MechanicMatters(level, SandboxCatalog.RegionIds[r], sol), Is.True,
                    $"{SandboxCatalog.RegionIds[r]} {l + 1}: mekanik kapatılınca çözüm bozulmalı");
            }
        }

        [Test]
        public void TestAreaWeatherCodesRoundTrip()
        {
            foreach (char c in "abcdefijk") Assert.That(SandboxRules.ToCode(SandboxRules.FromCode(c)), Is.EqualTo(c));
            Assert.That(SandboxRules.FromCode('i'), Is.EqualTo(WeatherType.Steam));
        }
    }
}

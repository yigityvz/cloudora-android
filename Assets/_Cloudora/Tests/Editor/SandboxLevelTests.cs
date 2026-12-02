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
            Assert.That(SandboxCatalog.RegionCount, Is.EqualTo(31), "16 HTML bölgesi + bölge 17-31");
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
                // Karma yalnızca yazı; Canlı Hava'nın anlatımı seçilen havadan gelir (aşağıda dördü de denenir).
                if (region.Demo == null) { Assert.That(region.Id == "karma" || region.Id == SandboxCatalog.LiveId, Is.True, region.Id); continue; }
                PlayIntro(region);
            }
            foreach (LiveWeather w in System.Enum.GetValues(typeof(LiveWeather))) PlayIntro(SandboxCatalog.LiveRegion(w));
        }

        private static void PlayIntro(SandboxRegion region)
        {
            Assert.That(region.Name, Is.Not.Empty); Assert.That(region.Rule, Is.Not.Empty);
            var s = SandboxRules.Create(region.Demo);
            foreach (var step in region.Steps)
            {
                bool ok = SandboxRules.CanApply(s, step.From, step.To);
                if (step.Try) Assert.That(ok, Is.False, $"{region.Name}: '{step.Text}' yapılamamalı");
                else { Assert.That(ok, Is.True, $"{region.Name}: '{step.Text}' yapılabilmeli"); SandboxRules.Apply(s, step.From, step.To); }
            }
            Assert.That(SandboxRules.Solved(s), Is.True, region.Name + ": anlatım çözümle bitmeli");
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
                string id = SandboxCatalog.RegionIds[r];
                if (id == SandboxCatalog.LiveId) continue; // LiveWeatherVariantsAreSolvableAndEachWeatherMatters
                // Ortak Gök kuralı değiştirmez, sırayı değiştirir: 4 oyuncunun her biri en az bir kez oynamalı.
                if (id == SandboxCatalog.CoopId) { Assert.That(sol.Count, Is.GreaterThanOrEqualTo(SandboxLevelGenerator.CoopMinMoves), $"coop {l + 1}: 4 oyuncuya sıra gelmeli"); continue; }
                Assert.That(SandboxLevelGenerator.MechanicMatters(level, SandboxCatalog.RegionIds[r], sol), Is.True,
                    $"{SandboxCatalog.RegionIds[r]} {l + 1}: mekanik kapatılınca çözüm bozulmalı");
            }
        }

        [Test]
        public void LiveWeatherVariantsAreSolvableAndEachWeatherMatters()
        {
            int region = System.Array.IndexOf(SandboxCatalog.RegionIds, SandboxCatalog.LiveId);
            Assert.That(SandboxCatalog.GeneratedLiveVariants, Is.EqualTo(SandboxCatalog.LevelsPerRegion));
            for (int l = 0; l < SandboxCatalog.LevelsPerRegion; l++)
            foreach (LiveWeather w in System.Enum.GetValues(typeof(LiveWeather)))
            {
                string name = $"live {l + 1} {w}";
                var plain = SandboxCatalog.Level(region, l); var v = SandboxCatalog.LiveLevel(l, w);
                var expected = SandboxLevelGenerator.WithWeather(plain, w, v.Props.Links);
                Assert.That(v.Tubes, Is.EqualTo(expected.Tubes), name + ": aynı tahta + seçilen hava");
                Assert.That(SandboxCodeWriter.Props(v.Props), Is.EqualTo(SandboxCodeWriter.Props(expected.Props)), name + ": hava mekaniği");
                if (w == LiveWeather.Windy) Assert.That(v.Props.Links, Is.Not.Null.And.Not.Empty, name);
                var s = SandboxRules.Create(v);
                Assert.That(Enumerable.Range(0, s.Config.N).Any(i => SandboxRules.Complete(s, i)), Is.False, name + ": başlangıçta tamamlanmış tüp olmamalı");
                var sol = SandboxRules.Solve(s, 250000);
                Assert.That(sol, Is.Not.Null, name + ": çözülebilir olmalı");
                Assert.That(sol.Count, Is.EqualTo(v.Solution), name + ": kayıtlı en kısa çözüm");
                Assert.That(SandboxLevelGenerator.ChangesSolution(v, plain, sol), Is.True, name + ": hava çözümü değiştirmeli");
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

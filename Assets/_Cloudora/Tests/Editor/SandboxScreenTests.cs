using System.Collections;
using System.Linq;
using Cloudora.Puzzle;
using Cloudora.Sandbox;
using Cloudora.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Cloudora.Tests.Editor
{
    public class SandboxScreenTests
    {
        private const string Prefab = "Assets/_Cloudora/Prefabs/CloudContainer.prefab";

        [Test]
        public void MainMenuShowsTestAreaOnlyWhenWiredAndOpensIt()
        {
            var host = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)); int opened = 0;
            try
            {
                var plain = MainMenuController.Create(host.GetComponent<Canvas>(), "green-valley", 21, null, () => true, _ => { }, () => true, _ => { });
                Assert.That(plain.GetComponentsInChildren<Button>(true).Any(b => b.name == "Test Alanı"), Is.False);
                var menu = MainMenuController.Create(host.GetComponent<Canvas>(), "green-valley", 21, null, () => true, _ => { }, () => true, _ => { }, null, null, null, () => opened++);
                var button = menu.GetComponentsInChildren<Button>(true).Single(b => b.name == "Test Alanı");
                button.onClick.Invoke();
                Assert.That(opened, Is.EqualTo(1));
                Assert.That(menu.transform.Find("MainMenu").gameObject.activeSelf, Is.False, "ana menü kapanmalı");
            }
            finally { Object.DestroyImmediate(host); foreach (var s in Object.FindObjectsByType<OpeningSplash>(FindObjectsSortMode.None)) Object.DestroyImmediate(s.gameObject); }
        }

        [UnityTest]
        public IEnumerator ListPlayUndoAndWinWithoutTouchingTheMainSave()
        {
            yield return new EnterPlayMode();
            string savePath = System.IO.Path.Combine(Application.persistentDataPath, "cloudora-save.json");
            string saveBefore = System.IO.File.Exists(savePath) ? System.IO.File.ReadAllText(savePath) : null;
            int motion = PlayerPrefs.GetInt("Cloudora.ReducedMotion", 0);
            string doneKey = SandboxScreen.PrefsPrefix + "steam.1"; int done = PlayerPrefs.GetInt(doneKey, 0);
            var host = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                PlayerPrefs.SetInt("Cloudora.ReducedMotion", 1); PlayerPrefs.DeleteKey(doneKey);
                var canvas = host.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = host.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1080, 1920);
                int exits = 0;
                var screen = SandboxScreen.Create(canvas, AssetDatabase.LoadAssetAtPath<CloudContainerView>(Prefab), null, () => exits++);
                screen.Open();
                yield return null;
                var levelButtons = screen.GetComponentsInChildren<Button>(true).Where(b => b.name.StartsWith("Level ")).ToArray();
                Assert.That(levelButtons.Length, Is.EqualTo(SandboxCatalog.RegionCount * SandboxCatalog.LevelsPerRegion), "her bölge için 5 bölüm düğmesi");

                screen.StartLevel(0, 0, false);
                yield return Wait(() => !screen.IsBusy);
                Assert.That(screen.Board.Views.Count, Is.EqualTo(SandboxCatalog.Level(0, 0).Tubes.Length));
                Assert.That(screen.Board.Views.Select(v => v.Elements.Count), Is.EqualTo(screen.State.Tubes.Select(t => t.Count)));

                var solution = SandboxRules.Solve(screen.State);
                var (a0, b0) = solution[0];
                screen.OnTubeClicked(a0); screen.OnTubeClicked(b0);
                yield return Wait(() => screen.State.Moves == 1 && !screen.IsBusy);
                screen.Undo();
                Assert.That(screen.State.Moves, Is.Zero, "Geri Al ilk duruma dönmeli");
                Assert.That(screen.Board.Views.Select(v => v.Elements.Count), Is.EqualTo(screen.State.Tubes.Select(t => t.Count)));

                foreach (var (a, b) in solution)
                {
                    int moves = screen.State.Moves;
                    screen.OnTubeClicked(a); screen.OnTubeClicked(b);
                    yield return Wait(() => screen.State.Moves == moves + 1 && !screen.IsBusy);
                }
                Assert.That(SandboxRules.Solved(screen.State), Is.True);
                yield return Wait(() => screen.transform.Find("Sandbox safe area/Sandbox result").gameObject.activeSelf);
                var texts = screen.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
                Assert.That(texts, Does.Contain("Bölüm tamam!"));
                Assert.That(SandboxScreen.IsDone(0, 0), Is.True, "Test Alanı ilerlemesi kaydedilmeli");
                string saveAfter = System.IO.File.Exists(savePath) ? System.IO.File.ReadAllText(savePath) : null;
                Assert.That(saveAfter, Is.EqualTo(saveBefore), "ana oyun kaydı değişmemeli");
            }
            finally
            {
                PlayerPrefs.SetInt("Cloudora.ReducedMotion", motion);
                if (done == 1) PlayerPrefs.SetInt(doneKey, 1); else PlayerPrefs.DeleteKey(doneKey);
                Object.Destroy(host);
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator IntroPlaysTheRegionStepsAndCloses()
        {
            yield return new EnterPlayMode();
            int motion = PlayerPrefs.GetInt("Cloudora.ReducedMotion", 0);
            var host = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                PlayerPrefs.SetInt("Cloudora.ReducedMotion", 1);
                var animator = host.AddComponent<MoveAnimator>();
                var root = DesignUI.Screen(host.transform, "Root");
                var intro = SandboxIntro.Create(root, AssetDatabase.LoadAssetAtPath<CloudContainerView>(Prefab), animator);
                var region = SandboxCatalog.Region(0);
                intro.Show(region, null);
                Assert.That(intro.IsOpen, Is.True);
                yield return null;
                Assert.That(intro.Caption, Is.EqualTo(region.Start));
                Assert.That(intro.Board.Views.Count, Is.EqualTo(region.Demo.Tubes.Length));
                yield return Wait(() => intro.Caption.StartsWith("1/"), 8f);
                Assert.That(intro.Caption, Does.Contain(region.Steps[0].Text));
                intro.Close();
                Assert.That(intro.IsOpen, Is.False);

                intro.Show(SandboxCatalog.Region(5), null); // Karma: yazı + 1. bölümün tahtası (adım yok)
                Assert.That(intro.Board.Views.Count, Is.EqualTo(SandboxCatalog.Level(5, 0).Tubes.Length));
                Assert.That(intro.Caption, Is.EqualTo(SandboxCatalog.Region(5).Start));
                intro.Close();
            }
            finally { PlayerPrefs.SetInt("Cloudora.ReducedMotion", motion); Object.Destroy(host); }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator LiveWeatherAndCoopAskBeforeTheLevelStarts()
        {
            yield return new EnterPlayMode();
            int motion = PlayerPrefs.GetInt("Cloudora.ReducedMotion", 0);
            var host = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                PlayerPrefs.SetInt("Cloudora.ReducedMotion", 1);
                var screen = SandboxScreen.Create(host.GetComponent<Canvas>(), AssetDatabase.LoadAssetAtPath<CloudContainerView>(Prefab), null, null);
                screen.Open();
                yield return null;
                int live = System.Array.IndexOf(SandboxCatalog.RegionIds, SandboxCatalog.LiveId), coop = System.Array.IndexOf(SandboxCatalog.RegionIds, SandboxCatalog.CoopId);
                Button Named(string name) => screen.GetComponentsInChildren<Button>(true).Single(b => b.name == name);

                Named($"Level {live + 1}-1").onClick.Invoke();
                Assert.That(screen.IsPickerOpen, Is.True, "önce hava seçilmeli");
                Assert.That(screen.State, Is.Null);
                Named("Weather Karlı").onClick.Invoke();
                Assert.That(screen.IsPickerOpen, Is.False);
                Assert.That(screen.Weather.Current, Is.EqualTo(LiveWeather.Snowy));
                var snowy = SandboxCatalog.LiveLevel(0, LiveWeather.Snowy);
                Assert.That(screen.State.Tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())), Is.EqualTo(snowy.Tubes));
                Assert.That(screen.State.Config.Frost.Any(x => x), Is.True, "karlı havada kırağı");
                Assert.That(screen.CurrentRegion.Name, Does.Contain("Karlı"));
                screen.GetComponentInChildren<SandboxIntro>(true).Close();
                yield return Wait(() => !screen.IsBusy);

                screen.ShowList();
                yield return null; // eski liste düğmeleri kare sonunda silinir
                Named($"Level {coop + 1}-1").onClick.Invoke();
                Assert.That(screen.IsPickerOpen, Is.True, "önce oyuncu sayısı seçilmeli");
                Named("Players 3").onClick.Invoke();
                Assert.That(screen.State.Config.Players, Is.EqualTo(3));
                screen.GetComponentInChildren<SandboxIntro>(true).Close();
                yield return Wait(() => !screen.IsBusy);
                var texts = screen.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
                Assert.That(texts.Any(x => x.Contains("Sıra 1. oyuncuda")), Is.True, "sıra göstergesi");
                var (a, b) = SandboxRules.Solve(screen.State)[0];
                screen.OnTubeClicked(a); screen.OnTubeClicked(b);
                yield return Wait(() => screen.State.Moves == 1 && !screen.IsBusy);
                screen.Undo();
                Assert.That(SandboxRules.TurnMovesLeft(screen.State), Is.EqualTo(3), "Geri Al sırayı da geri alır");
            }
            finally { PlayerPrefs.SetInt("Cloudora.ReducedMotion", motion); Object.Destroy(host); }
            yield return new ExitPlayMode();
        }

        private static IEnumerator Wait(System.Func<bool> done, float seconds = 10f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(done(), Is.True, "zaman aşımı");
        }
    }
}

using System.Collections;
using System.IO;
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
    // Oynanış denetimi: her bölgede anlatımı izler, sonra 1. bölümü oyuncu gibi dokunarak (gerçek animasyonlarla) çözer
    // ve her adımda ekran görüntüsü alır: Logs/SandboxPlaytest/<bölge>/. Normal test koşusunda çalışmaz (Explicit).
    // Çalıştırma: -runTests -testPlatform EditMode -testFilter Cloudora.Tests.Editor.SandboxPlaytestCapture
    [Explicit("Ekran görüntüsü üreten oynanış denetimi; elle çalıştırılır.")]
    public class SandboxPlaytestCapture
    {
        private const int Width = 750, Height = 1334;
        private Camera _camera;
        private RenderTexture _target;

        [UnityTest, Timeout(1800000)]
        public IEnumerator PlayEveryRegionLikeAPlayer()
        {
            yield return new EnterPlayMode();
            var cameraGo = new GameObject("PlaytestCamera", typeof(Camera)); _camera = cameraGo.GetComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor; _camera.backgroundColor = Color.black; _camera.orthographic = true; _camera.orthographicSize = Height * .5f;
            _target = new RenderTexture(Width, Height, 24); _camera.targetTexture = _target;
            var host = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)); var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = _camera; canvas.planeDistance = 10; canvas.scaleFactor = Width / 390f;
            var screen = SandboxScreen.Create(canvas, AssetDatabase.LoadAssetAtPath<CloudContainerView>("Assets/_Cloudora/Prefabs/CloudContainer.prefab"), null, null);
            screen.Open();
            yield return null;
            foreach (var safe in host.GetComponentsInChildren<SafeAreaFitter>(true)) { safe.enabled = false; var r = (RectTransform)safe.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
            var log = new System.Text.StringBuilder();
            try
            {
                // Canlı Hava dört havada da oynanır; Ortak Gök 2 oyuncuyla.
                var runs = new System.Collections.Generic.List<(int region, LiveWeather weather, string dir)>();
                for (int region = 0; region < SandboxCatalog.RegionCount; region++)
                {
                    string id = SandboxCatalog.RegionIds[region];
                    if (id == SandboxCatalog.LiveId) foreach (LiveWeather w in System.Enum.GetValues(typeof(LiveWeather))) runs.Add((region, w, $"{region + 1:00}-{id}-{w}"));
                    else runs.Add((region, LiveWeather.Sunny, $"{region + 1:00}-{id}"));
                }
                foreach (var (region, weather, name) in runs)
                {
                    string dir = "Logs/SandboxPlaytest/" + name; Directory.CreateDirectory(dir);
                    foreach (var old in Directory.GetFiles(dir, "*.png")) File.Delete(old);
                    screen.Weather.Current = weather; screen.Players = 2;
                    screen.StartLevel(region, 0, true);
                    var meta = screen.CurrentRegion;
                    log.AppendLine($"## {region + 1}. {meta.Name}");
                    var intro = host.GetComponentInChildren<SandboxIntro>(true);
                    yield return new WaitForSecondsRealtime(.4f);
                    Capture(dir, "a00-anlatim-baslangic"); log.AppendLine("anlatım: " + intro.Caption);
                    if (meta.Demo != null)
                    {
                        string last = intro.Caption;
                        for (int k = 0; k < meta.Steps.Length; k++)
                        {
                            // Seçim anı (kaynak tüp seçili) ve adım sonucu.
                            float end = Time.realtimeSinceStartup + 12f;
                            while (!intro.Caption.StartsWith($"{k + 1}/") && Time.realtimeSinceStartup < end) yield return null;
                            yield return new WaitForSecondsRealtime(.25f);
                            Capture(dir, $"a{k + 1:00}-anlatim-adim"); log.AppendLine($"adım {k + 1}: {intro.Caption}");
                        }
                    }
                    intro.Close();
                    yield return new WaitForSecondsRealtime(.35f);
                    Capture(dir, "b00-acilis-yerlesme");
                    { float until = Time.realtimeSinceStartup + 10f; while (screen.IsBusy && Time.realtimeSinceStartup < until) yield return null; }
                    Capture(dir, "b00-bolum1-baslangic");
                    var sol = SandboxRules.Solve(screen.State, 250000);
                    for (int m = 0; m < sol.Count; m++)
                    {
                        var (a, b) = sol[m];
                        int before = screen.State.Moves, queue = screen.State.QueueIndex, tilts = screen.State.TiltsLeft;
                        if (a == SandboxRules.TiltMove) screen.TryTilt(); // Eğ: oyuncu düğmeye basar
                        else if (a >= 0)
                        {
                            screen.OnTubeClicked(a);
                            if (m == 0) { yield return new WaitForSecondsRealtime(.2f); Capture(dir, "b00-secim"); }
                            screen.OnTubeClicked(b);
                        }
                        else screen.OnTubeClicked(b);
                        float end = Time.realtimeSinceStartup + 10f;
                        while (((a == SandboxRules.TiltMove ? screen.State.TiltsLeft == tilts : a >= 0 ? screen.State.Moves == before : screen.State.QueueIndex == queue) || screen.IsBusy) && Time.realtimeSinceStartup < end) yield return null;
                        yield return new WaitForSecondsRealtime(.35f);
                        Capture(dir, $"b{m + 1:00}-hamle");
                        log.AppendLine($"hamle {m + 1}: {(a == SandboxRules.TiltMove ? "eğ" : a < 0 ? "yerleştir" : (a + 1).ToString())} -> {b + 1} | {string.Join("/", screen.State.Tubes.Select(t => new string(t.Select(SandboxRules.ToCode).ToArray())))}");
                    }
                    yield return new WaitForSecondsRealtime(2.2f);
                    Capture(dir, "c00-sonuc");
                    log.AppendLine("çözüldü: " + SandboxRules.Solved(screen.State));
                    File.WriteAllText("Logs/SandboxPlaytest/oynanis.txt", log.ToString());
                }
            }
            finally
            {
                File.WriteAllText("Logs/SandboxPlaytest/oynanis.txt", log.ToString());
                Object.Destroy(host); Object.Destroy(cameraGo); _target.Release();
            }
            yield return new ExitPlayMode();
        }

        private void Capture(string dir, string name)
        {
            Canvas.ForceUpdateCanvases();
            _camera.cullingMask = ~0;
            _camera.Render();
            RenderTexture.active = _target;
            var png = new Texture2D(Width, Height, TextureFormat.RGB24, false); png.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); png.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), png.EncodeToPNG());
            Object.Destroy(png); RenderTexture.active = null;
        }
    }
}

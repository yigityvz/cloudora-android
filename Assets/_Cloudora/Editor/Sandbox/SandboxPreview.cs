using System.IO;
using System.Reflection;
using Cloudora.Puzzle;
using Cloudora.Sandbox;
using Cloudora.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudora.Editor.Sandbox
{
    // Test Alanı ekranlarının PNG önizlemesi: Logs/SandboxPreview/. Proje varlıklarına yazmaz.
    // Batch: Unity.exe -batchmode -quit -projectPath <proje> -executeMethod Cloudora.Editor.Sandbox.SandboxPreview.RunBatch
    public static class SandboxPreview
    {
        private const string Dir = "Logs/SandboxPreview";

        [MenuItem("Cloudora/Test Alanı/Ekran Önizlemesi")]
        public static void RunBatch()
        {
            Directory.CreateDirectory(Dir);
            Capture("list", -1, 0);
            foreach (var (region, level) in new[] { (0, 0), (2, 4), (4, 4), (5, 3), (6, 2), (7, 3), (10, 4), (11, 2), (14, 3), (15, 4) })
                Capture($"play-{SandboxCatalog.RegionIds[region]}-{level + 1}", region, level);
            Capture("intro-frost", 2, -1);
            Capture("intro-karma", 5, -1);
            // Bölge 17+ : her bölgenin ilk ve son bölümü, anlatımı
            for (int region = SandboxCatalog.BaseRegionCount; region < SandboxCatalog.RegionCount; region++)
            {
                string id = SandboxCatalog.RegionIds[region];
                Capture($"play-{id}-1", region, 0);
                Capture($"play-{id}-5", region, 4);
                Capture($"intro-{id}", region, -1);
            }
            // Canlı Hava: her hava için 1. bölüm ve anlatım; seçim kartları.
            int live = System.Array.IndexOf(SandboxCatalog.RegionIds, SandboxCatalog.LiveId), coop = System.Array.IndexOf(SandboxCatalog.RegionIds, SandboxCatalog.CoopId);
            foreach (LiveWeather w in System.Enum.GetValues(typeof(LiveWeather)))
            {
                var weather = w;
                Capture($"play-live-{w}-1", live, 0, s => s.Weather.Current = weather);
                Capture($"play-live-{w}-5", live, 4, s => s.Weather.Current = weather);
                Capture($"intro-live-{w}", live, -1, s => s.Weather.Current = weather);
            }
            Capture("picker-live", -2, 0, s => s.Enter(live, 0));
            Capture("picker-coop", -2, 0, s => s.Enter(coop, 0));
            Capture("play-coop-4p", coop, 2, s => s.Players = 4);
            Debug.Log("CLOUDORA_SANDBOX_PREVIEW PASS");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void Capture(string name, int region, int level, System.Action<SandboxScreen> setup = null)
        {
            const int width = 750, height = 1334;
            var cameraGo = new GameObject("PreviewCamera", typeof(Camera)); var camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black; camera.orthographic = true; camera.orthographicSize = height * .5f; camera.cullingMask = 1 << 31;
            var target = new RenderTexture(width, height, 24); camera.targetTexture = target;
            var host = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)); var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10; canvas.scaleFactor = width / 390f;
            try
            {
                Canvas.ForceUpdateCanvases();
                var prefab = AssetDatabase.LoadAssetAtPath<CloudContainerView>("Assets/_Cloudora/Prefabs/CloudContainer.prefab");
                var screen = SandboxScreen.Create(canvas, prefab, null, null);
                screen.gameObject.SetActive(true);
                setup?.Invoke(screen);
                if (region == -2) { } // kurulum her şeyi yaptı (seçim kartı)
                else if (region >= 0 && level >= 0) screen.StartLevel(region, level, false);
                else if (region >= 0) { screen.StartLevel(region, 0, true); }
                else screen.ShowList();
                foreach (var safe in host.GetComponentsInChildren<SafeAreaFitter>(true)) { safe.enabled = false; var r = (RectTransform)safe.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
                for (int pass = 0; pass < 3; pass++)
                {
                    Canvas.ForceUpdateCanvases();
                    foreach (var fit in host.GetComponentsInChildren<DesignScreenFit>(true)) fit.Apply();
                    foreach (var layout in host.GetComponentsInChildren<AdaptiveBoardLayout>(true)) layout.GetType().GetMethod("Apply", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(layout, null);
                    foreach (var grid in host.GetComponentsInChildren<GridLayoutGroup>(true)) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)grid.transform);
                    foreach (var fit in host.GetComponentsInChildren<SandboxListFit>(true)) fit.GetType().GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(fit, null);
                    foreach (var b in host.GetComponentsInChildren<MonoBehaviour>(true)) if (b is DesignModalFit || b is EssenceSymbolFit) b.GetType().GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(b, null);
                    foreach (var board in host.GetComponentsInChildren<SandboxBoardView>(true)) board.Sync();
                }
                foreach (var t in host.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                var png = new Texture2D(width, height, TextureFormat.RGB24, false); png.ReadPixels(new Rect(0, 0, width, height), 0, 0); png.Apply();
                File.WriteAllBytes(Path.Combine(Dir, name + ".png"), png.EncodeToPNG());
                Object.DestroyImmediate(png);
            }
            finally
            {
                RenderTexture.active = null; Object.DestroyImmediate(host); Object.DestroyImmediate(cameraGo); target.Release(); Object.DestroyImmediate(target);
                foreach (var splash in Object.FindObjectsByType<OpeningSplash>(FindObjectsSortMode.None)) Object.DestroyImmediate(splash.gameObject);
            }
        }
    }
}

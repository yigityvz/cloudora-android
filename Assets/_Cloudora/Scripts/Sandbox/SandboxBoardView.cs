using System;
using System.Collections.Generic;
using Cloudora.Puzzle;
using Cloudora.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudora.Sandbox
{
    // Test Alanı tahtası: ana oyunun cam tüpleri (CloudContainerView) + Test Alanı rozetleri, gölgeleri ve bağ çizgileri.
    // Tüplerin içeriğini yalnızca SandboxState belirler; tüp görünümünün kendi kural kodu kullanılmaz.
    public sealed class SandboxBoardView : MonoBehaviour
    {
        private readonly List<CloudContainerView> _views = new();
        private readonly List<Image> _shades = new();
        private readonly List<DesignPanel> _badges = new();
        private readonly List<Text> _badgeTexts = new();
        private readonly List<WeatherGlyph> _badgeGlyphs = new();
        private RectTransform _board, _overlay;
        private SandboxLinkGraphic _links;
        private SandboxState _state;
        private RectTransform _queueRoot;
        private Text _queueLabel;
        private readonly List<DesignPanel> _queueChips = new();
        private readonly List<WeatherGlyph> _queueGlyphs = new();
        private static readonly Color PendingGlow = new(1f, .84f, .36f);

        public IReadOnlyList<CloudContainerView> Views => _views;
        public bool QueueBelow; // bülten paneli tüplerin altında (oyun ekranı) ya da üstünde (anlatım)
        public SandboxState State => _state;

        // board: tüplerin dizildiği GridLayoutGroup; overlay: 390 birimlik tasarım katmanı (rozet ve çizgiler).
        public static SandboxBoardView Attach(RectTransform board, RectTransform overlay)
        {
            var view = board.gameObject.AddComponent<SandboxBoardView>();
            view._board = board; view._overlay = overlay;
            var lines = DesignUI.Rect(overlay, "Sandbox links", 0, 0, 0, 0);
            lines.anchorMin = Vector2.zero; lines.anchorMax = Vector2.one; lines.offsetMin = lines.offsetMax = Vector2.zero;
            view._links = lines.gameObject.AddComponent<SandboxLinkGraphic>(); view._links.raycastTarget = false;
            return view;
        }

        public void Build(SandboxState state, CloudContainerView prefab, Action<int> onClicked)
        {
            Clear();
            _state = state;
            for (int i = 0; i < state.Config.N; i++)
            {
                int index = i;
                var cloud = Instantiate(prefab, _board);
                cloud.name = $"Sandbox_Cloud_{i + 1}";
                cloud.Initialize(SandboxRules.Capacity, state.Tubes[i], _ => onClicked?.Invoke(index));
                var shade = new GameObject("Sandbox shade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                shade.transform.SetParent(cloud.transform, false); shade.raycastTarget = false;
                var sr = shade.rectTransform; sr.anchorMin = new Vector2(.12f, .03f); sr.anchorMax = new Vector2(.88f, .97f); sr.offsetMin = sr.offsetMax = Vector2.zero;
                _views.Add(cloud); _shades.Add(shade);

                var badge = DesignUI.Panel(_overlay, "Sandbox badge", 0, 0, 64, 18, "#1e4e6ef2", "#163b55f2", 9, "#cfe9f566", 1);
                badge.raycastTarget = false; badge.rectTransform.pivot = new Vector2(.5f, 0);
                var glyph = DesignUI.Rect(badge.transform, "Seal colour", 3, 2, 14, 14).gameObject.AddComponent<WeatherGlyph>(); glyph.raycastTarget = false;
                var text = DesignUI.Label(badge.transform, "", 2, 0, 60, 18, 9, DesignUI.White, TextAnchor.MiddleCenter);
                text.raycastTarget = false;
                _badges.Add(badge); _badgeTexts.Add(text); _badgeGlyphs.Add(glyph);
            }
            Sync();
        }

        public void Clear()
        {
            foreach (var v in _views) if (v) DesignUI.Remove(v.gameObject);
            foreach (var b in _badges) if (b) DesignUI.Remove(b.gameObject);
            _views.Clear(); _shades.Clear(); _badges.Clear(); _badgeTexts.Clear(); _badgeGlyphs.Clear();
            _state = null;
            if (_links) _links.Clear();
            if (_queueRoot) _queueRoot.gameObject.SetActive(false);
        }

        public void SetState(SandboxState state) { _state = state; Sync(); }

        public void Sync()
        {
            if (_state == null) return;
            var c = _state.Config;
            for (int i = 0; i < _views.Count; i++)
            {
                _views[i].RestoreElements(_state.Tubes[i]);
                bool sealedTube = c.Seal[i] >= 0 && !_state.Open[i];
                var shade = _shades[i];
                var sr = shade.rectTransform;
                sr.anchorMin = new Vector2(.12f, c.Thin[i] ? .5f : .03f);
                if (_state.Iced[i]) shade.color = new Color(.78f, .93f, 1f, .5f);
                else if (c.Thin[i]) shade.color = new Color(.04f, .09f, .16f, .62f);
                else if (c.Dark[i]) shade.color = new Color(.03f, .05f, .12f, .42f);
                else if (sealedTube) shade.color = new Color(.05f, .08f, .15f, .3f);
                else shade.color = Color.clear;
                shade.enabled = shade.color.a > 0;

                string label = BadgeText(i, out bool urgent);
                var badge = _badges[i];
                badge.gameObject.SetActive(label.Length > 0);
                bool showSeal = sealedTube;
                _badgeGlyphs[i].gameObject.SetActive(showSeal);
                if (showSeal) _badgeGlyphs[i].SetElement((WeatherType)c.Seal[i]);
                _badgeTexts[i].text = label;
                float width = Mathf.Clamp(label.Length * 6.2f + (showSeal ? 26 : 14), 34, 96);
                badge.rectTransform.sizeDelta = new Vector2(width, 18);
                float textLeft = showSeal ? 18 : 2;
                _badgeTexts[i].rectTransform.anchoredPosition = new Vector2(textLeft, 0);
                _badgeTexts[i].rectTransform.sizeDelta = new Vector2((width - textLeft - 2) * 3, 18 * 3);
                var top = sealedTube ? CloudContainerView.GetColor((WeatherType)c.Seal[i]) : urgent ? new Color(.86f, .3f, .36f, .96f) : new Color(.12f, .31f, .43f, .95f);
                badge.Top = top; badge.Bottom = Color.Lerp(top, Color.black, .25f); badge.SetAllDirty();
                _badgeTexts[i].color = sealedTube && ((Color)top).grayscale > .6f ? DesignUI.Ink : DesignUI.White;
                // Bülten: düşen hava için seçilebilir tüpler parlar.
                if (c.HasQueue) _views[i].SetTransferHighlight(PendingGlow, _state.Pending && SandboxRules.CanPlace(_state, i) ? .55f : 0f);
            }
            SyncQueue();
            LateUpdate();
        }

        // Hava Durumu Bülteni: sıradaki 3 hava ve sayaç.
        private void SyncQueue()
        {
            var c = _state.Config;
            if (!c.HasQueue) { if (_queueRoot) _queueRoot.gameObject.SetActive(false); return; }
            if (!_queueRoot)
            {
                _queueRoot = DesignUI.Rect(_overlay, "Sandbox bulletin", 0, 0, 190, 34);
                var back = DesignUI.Panel(_queueRoot, "Back", 0, 0, 190, 34, "#173f5cf2", "#0f2c44f2", 12, "#cfe9f566", 1); back.raycastTarget = false;
                _queueLabel = DesignUI.Label(_queueRoot, "", 8, 0, 74, 34, 10, DesignUI.White, TextAnchor.MiddleLeft); _queueLabel.raycastTarget = false;
                for (int k = 0; k < 3; k++)
                {
                    var chip = DesignUI.Panel(_queueRoot, "Next " + (k + 1), 86 + k * 34, 4, 26, 26, "#ffffff", "#dddddd", 8, "#ffffff88", 1); chip.raycastTarget = false;
                    var glyph = DesignUI.Rect(chip.transform, "Glyph", 4, 4, 18, 18).gameObject.AddComponent<WeatherGlyph>(); glyph.raycastTarget = false;
                    _queueChips.Add(chip); _queueGlyphs.Add(glyph);
                }
            }
            _queueRoot.gameObject.SetActive(true);
            _queueRoot.SetAsLastSibling();
            int left = c.QueueEvery - _state.Moves % c.QueueEvery;
            _queueLabel.text = _state.QueueIndex >= c.Queue.Length ? "BÜLTEN BOŞ" : _state.Pending ? "BÜLTEN: SEÇ" : $"BÜLTEN {left}";
            for (int k = 0; k < 3; k++)
            {
                int at = _state.QueueIndex + k; bool has = at < c.Queue.Length;
                _queueChips[k].gameObject.SetActive(has);
                if (!has) continue;
                var col = CloudContainerView.GetColor(c.Queue[at]);
                if (k > 0) col = Color.Lerp(col, new Color(.1f, .2f, .3f), .35f);
                _queueChips[k].Top = col; _queueChips[k].Bottom = Color.Lerp(col, Color.black, .2f); _queueChips[k].SetAllDirty();
                _queueGlyphs[k].SetElement(c.Queue[at]);
            }
        }

        private string BadgeText(int i, out bool urgent)
        {
            var c = _state.Config; var s = _state; urgent = false;
            var parts = new List<string>();
            if (c.Seal[i] >= 0 && !s.Open[i]) parts.Add("KİLİT");
            if (c.Frost[i])
            {
                if (s.Iced[i]) parts.Add("DONDU");
                else { int left = SandboxRules.FrostLimit - s.Timer[i]; parts.Add("KIRAĞI " + left); urgent |= left <= 1; }
            }
            if (c.Storm[i] > 0 && !s.Done[i]) { int left = Math.Max(0, c.Storm[i] - s.Moves); parts.Add("FIRTINA " + left); urgent |= left <= 2; }
            if (c.Drip[i] >= 0) { int left = c.Every - s.Moves % c.Every; parts.Add("SAĞANAK " + left); urgent |= left == 1; }
            if (c.Dark[i]) parts.Add("KARA");
            if (c.Tornado[i]) parts.Add("HORTUM");
            if (c.Drizzle[i]) parts.Add("ÇİSENTİ");
            if (c.Well[i]) parts.Add("KUYU");
            if (c.Thin[i]) parts.Add("İNCE");
            if (c.Mirror[i]) parts.Add("AYNA");
            if (c.Mill[i]) parts.Add("DEĞİRMEN");
            if (c.Link[i] >= 0) parts.Add("BAĞLI");
            foreach (var pipe in c.Pipes) if (pipe[0] == i || pipe[1] == i) { parts.Add("BORU"); break; }
            if (c.Echo[i]) parts.Add("YANKI");
            return string.Join(" ", parts);
        }

        private void LateUpdate()
        {
            if (_state == null || _views.Count == 0) return;
            var c = _state.Config;
            _links.Clear();
            for (int i = 0; i < _views.Count; i++)
            {
                var body = _views[i].VisualBody ? _views[i].VisualBody : (RectTransform)_views[i].transform;
                _badges[i].rectTransform.anchoredPosition = TopOf(body) + new Vector2(0, 3);
                if (c.Link[i] > i) _links.Add(TopOf(Body(i)) + Vector2.down * 6, TopOf(Body(c.Link[i])) + Vector2.down * 6, new Color(.62f, .93f, 1f, .8f));
                if (c.Drip[i] >= 0) _links.Add(TopOf(Body(i)) + Vector2.down * 10, TopOf(Body(c.Drip[i])) + Vector2.down * 10, new Color(.35f, .62f, 1f, .9f));
            }
            // Birleşik Kaplar: tüplerin dibinde boru.
            foreach (var pipe in c.Pipes)
            {
                var a = BottomOf(Body(pipe[0])) + Vector2.up * 7; var b = BottomOf(Body(pipe[1])) + Vector2.up * 7;
                _links.Add(a, b, new Color(.55f, .66f, .76f, .95f), 7f);
                _links.Add(a, b, new Color(.2f, .32f, .42f, .95f), 3f);
            }
            // Yankı: bekleyen tekrar soluk bir okla gösterilir.
            foreach (var e in _state.Echoes)
                _links.Add(TopOf(Body(e.From)) + Vector2.up * 24, TopOf(Body(e.To)) + Vector2.up * 24, new Color(.8f, .7f, 1f, .45f), 3f, true);
            if (_queueRoot && _queueRoot.gameObject.activeSelf)
            {
                float top = float.MinValue, bottom = float.MaxValue, x = 0;
                for (int i = 0; i < _views.Count; i++) { var p = TopOf(Body(i)); top = Mathf.Max(top, p.y); bottom = Mathf.Min(bottom, BottomOf(Body(i)).y); x += p.x; }
                _queueRoot.pivot = new Vector2(.5f, QueueBelow ? 1 : 0);
                _queueRoot.anchoredPosition = new Vector2(x / _views.Count, QueueBelow ? bottom - 18 : top + 30);
            }
            _links.SetVerticesDirty();
        }

        private RectTransform Body(int i) => _views[i].VisualBody ? _views[i].VisualBody : (RectTransform)_views[i].transform;

        // Tüpün üst ortası, overlay'in sol-üst kökenli tasarım koordinatında (DesignUI ile aynı: y aşağı artar).
        private Vector2 BottomOf(RectTransform body) => Point(body, body.rect.yMin);
        private Vector2 TopOf(RectTransform body) => Point(body, body.rect.yMax);

        private Vector2 Point(RectTransform body, float y)
        {
            var r = body.rect;
            Vector3 world = body.TransformPoint(new Vector3(r.center.x, y, 0));
            Vector3 local = _overlay.InverseTransformPoint(world);
            var o = _overlay.rect;
            return new Vector2(local.x - o.xMin, local.y - o.yMax);
        }

        // Birleşik Kaplar akışı: borudan akan havanın rengiyle küçük bir damla.
        public void Flow(int from, int to, WeatherType type)
        {
            if (from < 0 || to < 0 || from >= _views.Count || to >= _views.Count) return;
            _links.AddPacket(BottomOf(Body(from)) + Vector2.up * 7, BottomOf(Body(to)) + Vector2.up * 7, CloudContainerView.GetColor(type));
            Pulse(to, CloudContainerView.GetColor(type));
        }

        public void Pulse(int i, Color tint)
        {
            if (i < 0 || i >= _views.Count) return;
            StartCoroutine(PulseRoutine(_views[i], tint));
        }

        private static System.Collections.IEnumerator PulseRoutine(CloudContainerView v, Color tint)
        {
            for (float t = 0; t < .45f; t += Time.unscaledDeltaTime)
            {
                if (!v) yield break;
                v.SetTransferHighlight(tint, Mathf.Sin(t / .45f * Mathf.PI) * .9f);
                yield return null;
            }
            if (v) v.SetTransferHighlight(tint, 0);
        }
    }

    // Bağlı bulut ve sağanak çizgileri (tasarım katmanında, tüplerin üst kenarında).
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SandboxLinkGraphic : MaskableGraphic
    {
        public const float PacketSeconds = .45f;
        private readonly List<(Vector2 a, Vector2 b, Color c, float width, bool arrow)> _segments = new();
        private readonly List<(Vector2 a, Vector2 b, Color c, float start)> _packets = new();
        public void Clear() { _segments.Clear(); SetVerticesDirty(); }
        public void Add(Vector2 a, Vector2 b, Color c, float width = 3.5f, bool arrow = false) => _segments.Add((a, b, c, width, arrow));
        public void AddPacket(Vector2 a, Vector2 b, Color c) { _packets.Add((a, b, c, Time.realtimeSinceStartup)); SetVerticesDirty(); }

        private void Update()
        {
            if (_packets.Count == 0) return;
            _packets.RemoveAll(p => Time.realtimeSinceStartup - p.start > PacketSeconds);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            Vector2 P(Vector2 v) => new(r.xMin + v.x, r.yMax + v.y);
            foreach (var (a, b, c, width, arrow) in _segments)
            {
                UIShapes.Line(vh, P(a), P(b), width, c);
                if (!arrow || (b - a).sqrMagnitude < 1) continue;
                var d = (P(b) - P(a)).normalized; var n = new Vector2(-d.y, d.x);
                UIShapes.Line(vh, P(b), P(b) - d * 9 + n * 6, width, c);
                UIShapes.Line(vh, P(b), P(b) - d * 9 - n * 6, width, c);
            }
            foreach (var (a, b, c, start) in _packets)
            {
                float t = Mathf.Clamp01((Time.realtimeSinceStartup - start) / PacketSeconds);
                var at = P(Vector2.Lerp(a, b, Mathf.SmoothStep(0, 1, t)));
                UIShapes.Line(vh, at + Vector2.left * 4, at + Vector2.right * 4, 8, c);
            }
        }
    }
}

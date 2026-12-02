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
        private readonly List<SandboxIcon[]> _badgeIcons = new();
        private readonly List<Text[]> _badgeNums = new();
        private readonly List<WeatherGlyph> _badgeGlyphs = new();
        public const int BadgeSlots = 3;
        private RectTransform _board, _overlay;
        private SandboxLinkGraphic _links;
        private SandboxState _state;
        private RectTransform _queueRoot;
        private Text _queueLabel;
        private readonly List<DesignPanel> _queueChips = new();
        private readonly List<WeatherGlyph> _queueGlyphs = new();
        private static readonly Color PendingGlow = new(1f, .84f, .36f);
        // Ortak Gök oyuncu renkleri: turuncu, mavi, yeşil, pembe.
        public static readonly Color[] PlayerColors = { new(1f, .55f, .26f), new(.3f, .76f, 1f), new(.48f, .88f, .48f), new(1f, .44f, .71f) };
        private DesignPanel _queueBack;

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

        private Action<int> _onClicked;

        public void Build(SandboxState state, CloudContainerView prefab, Action<int> onClicked)
        {
            Clear();
            _onClicked = onClicked;
            _state = state;
            for (int i = 0; i < state.Config.N; i++)
            {
                int index = i;
                var cloud = Instantiate(prefab, _board);
                cloud.name = $"Sandbox_Cloud_{i + 1}";
                // Nefes alan tüpün camı kapasitesine göre; ince bulut 4'lük camda üst yarısı kapalı gösterilir.
                cloud.Initialize(state.Config.BreathStart[i] >= 0 ? state.Caps[i] : SandboxRules.Capacity, state.Tubes[i], _ => onClicked?.Invoke(index));
                _views.Add(cloud); _shades.Add(MakeShade(cloud));

                var badge = DesignUI.Panel(_overlay, "Sandbox badge", 0, 0, 64, 18, "#1e4e6ef2", "#163b55f2", 9, "#cfe9f566", 1);
                badge.raycastTarget = false; badge.rectTransform.pivot = new Vector2(.5f, 0);
                var glyph = DesignUI.Rect(badge.transform, "Seal colour", 3, 2, 14, 14).gameObject.AddComponent<WeatherGlyph>(); glyph.raycastTarget = false;
                var icons = new SandboxIcon[BadgeSlots]; var nums = new Text[BadgeSlots];
                for (int k = 0; k < BadgeSlots; k++)
                {
                    icons[k] = DesignUI.Rect(badge.transform, "Icon " + k, 0, 2, 14, 14).gameObject.AddComponent<SandboxIcon>(); icons[k].raycastTarget = false;
                    nums[k] = DesignUI.Label(badge.transform, "", 0, 0, 14, 18, 11, DesignUI.White, TextAnchor.MiddleLeft); nums[k].raycastTarget = false;
                }
                _badges.Add(badge); _badgeIcons.Add(icons); _badgeNums.Add(nums); _badgeGlyphs.Add(glyph);
            }
            Sync();
        }

        private static Image MakeShade(CloudContainerView cloud)
        {
            var shade = new GameObject("Sandbox shade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            shade.transform.SetParent(cloud.transform, false); shade.raycastTarget = false;
            var sr = shade.rectTransform; sr.anchorMin = new Vector2(.12f, .03f); sr.anchorMax = new Vector2(.88f, .97f); sr.offsetMin = sr.offsetMax = Vector2.zero;
            return shade;
        }

        public void Clear()
        {
            foreach (var v in _views) if (v) DesignUI.Remove(v.gameObject);
            foreach (var b in _badges) if (b) DesignUI.Remove(b.gameObject);
            _views.Clear(); _shades.Clear(); _badges.Clear(); _badgeIcons.Clear(); _badgeNums.Clear(); _badgeGlyphs.Clear();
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
                if (c.BreathStart[i] >= 0 && _views[i].Capacity != _state.Caps[i])
                {
                    // Nefes: cam yeni kapasiteyle yeniden kurulur (Initialize çocukları siler; gölge yeniden eklenir).
                    int index = i; var click = _onClicked;
                    _views[i].Initialize(_state.Caps[i], _state.Tubes[i], _ => click?.Invoke(index));
                    _shades[i] = MakeShade(_views[i]);
                }
                _views[i].RestoreElements(_state.Tubes[i]);
                bool sealedTube = c.Seal[i] >= 0 && !_state.Open[i];
                var shade = _shades[i];
                var sr = shade.rectTransform;
                sr.anchorMin = new Vector2(.12f, c.Thin[i] ? .5f : .03f);
                if (_state.Iced[i]) shade.color = new Color(.78f, .93f, 1f, .5f);
                else if (c.Thin[i]) shade.color = new Color(.04f, .09f, .16f, .62f);
                else if (SandboxRules.IsDark(_state, i)) shade.color = new Color(.03f, .05f, .12f, .42f);
                else if (sealedTube) shade.color = new Color(.05f, .08f, .15f, .3f);
                else shade.color = Color.clear;
                shade.enabled = shade.color.a > 0;

                var items = BadgeItems(i, out bool urgent);
                var badge = _badges[i];
                badge.gameObject.SetActive(items.Count > 0);
                var top = sealedTube ? CloudContainerView.GetColor((WeatherType)c.Seal[i]) : urgent ? new Color(.86f, .3f, .36f, .96f) : new Color(.12f, .31f, .43f, .95f);
                var ink = sealedTube && top.grayscale > .6f ? DesignUI.Ink : DesignUI.White;
                float x = 4;
                for (int k = 0; k < BadgeSlots; k++)
                {
                    var icon = _badgeIcons[i][k]; var num = _badgeNums[i][k];
                    bool used = k < items.Count;
                    icon.gameObject.SetActive(used); num.gameObject.SetActive(used && items[k].num != null);
                    if (!used) continue;
                    icon.SetKind(items[k].kind); icon.color = ink;
                    icon.rectTransform.anchoredPosition = new Vector2(x, -2); x += 15;
                    if (items[k].kind == SandboxIconKind.Lock)
                    {
                        _badgeGlyphs[i].rectTransform.anchoredPosition = new Vector2(x, -2); x += 15;
                    }
                    if (items[k].num != null)
                    {
                        num.text = items[k].num; num.color = ink;
                        float w = 7.5f * items[k].num.Length + 1;
                        num.rectTransform.anchoredPosition = new Vector2(x, 0); num.rectTransform.sizeDelta = new Vector2(w * 3, 18 * 3); x += w;
                    }
                    x += 3;
                }
                _badgeGlyphs[i].gameObject.SetActive(sealedTube);
                if (sealedTube) _badgeGlyphs[i].SetElement((WeatherType)c.Seal[i]);
                badge.rectTransform.sizeDelta = new Vector2(Mathf.Max(22, x + 1), 18);
                badge.Top = top; badge.Bottom = Color.Lerp(top, Color.black, .25f); badge.SetAllDirty();
                // Bülten: düşen hava için seçilebilir tüpler parlar.
                if (c.HasQueue) _views[i].SetTransferHighlight(PendingGlow, _state.Pending && SandboxRules.CanPlace(_state, i) ? .55f : 0f);
            }
            SyncQueue();
            LateUpdate();
        }

        // Bilgi paneli: bülten (sıradaki 3 hava), mevsim sırası, jet akımı sayacı, gündüz/gece saati.
        private void SyncQueue()
        {
            var c = _state.Config;
            bool show = c.HasQueue || c.HasSeasons || c.JetEvery > 0 || c.DayEvery > 0 || c.HasOrders || c.Players > 1;
            if (!show) { if (_queueRoot) _queueRoot.gameObject.SetActive(false); return; }
            if (!_queueRoot)
            {
                _queueRoot = DesignUI.Rect(_overlay, "Sandbox bulletin", 0, 0, 190, 34);
                var back = DesignUI.Panel(_queueRoot, "Back", 0, 0, 190, 34, "#173f5cf2", "#0f2c44f2", 12, "#cfe9f566", 1); back.raycastTarget = false; _queueBack = back;
                _queueLabel = DesignUI.Label(_queueRoot, "", 8, 0, 78, 34, 10, DesignUI.White, TextAnchor.MiddleLeft); _queueLabel.raycastTarget = false;
                _queueLabel.horizontalOverflow = HorizontalWrapMode.Overflow; // "SİPARİŞ TAMAM" tek satır (çip yokken yer var)
                for (int k = 0; k < 3; k++)
                {
                    var chip = DesignUI.Panel(_queueRoot, "Next " + (k + 1), 86 + k * 34, 4, 26, 26, "#ffffff", "#dddddd", 8, "#ffffff88", 1); chip.raycastTarget = false;
                    var glyph = DesignUI.Rect(chip.transform, "Glyph", 4, 4, 18, 18).gameObject.AddComponent<WeatherGlyph>(); glyph.raycastTarget = false;
                    _queueChips.Add(chip); _queueGlyphs.Add(glyph);
                }
            }
            _queueRoot.gameObject.SetActive(true);
            _queueRoot.SetAsLastSibling();
            var chips = new List<WeatherType>();
            Color? chipColour = null; // Ortak Gök: çipler oyuncu renginde, kalan hamle sayısı kadar
            _queueBack.Top = DesignUI.C("#173f5cf2"); _queueBack.Bottom = DesignUI.C("#0f2c44f2");
            if (c.HasQueue)
            {
                int left = c.QueueEvery - _state.Moves % c.QueueEvery;
                _queueLabel.text = _state.QueueIndex >= c.Queue.Length ? "BÜLTEN BOŞ" : _state.Pending ? "BÜLTEN: SEÇ" : $"BÜLTEN {left}";
                for (int k = _state.QueueIndex; k < c.Queue.Length && chips.Count < 3; k++) chips.Add(c.Queue[k]);
            }
            else if (c.HasSeasons)
            {
                _queueLabel.text = _state.SeasonIndex >= c.Seasons.Length ? "MEVSİM TAMAM" : "MEVSİM";
                for (int k = _state.SeasonIndex; k < c.Seasons.Length && chips.Count < 3; k++) chips.Add(c.Seasons[k]);
            }
            else if (c.JetEvery > 0) _queueLabel.text = $"AKIM {c.JetEvery - _state.Moves % c.JetEvery}";
            else if (c.DayEvery > 0)
            {
                bool night = SandboxRules.IsNight(_state);
                _queueLabel.text = (night ? "GECE " : "GÜNDÜZ ") + SandboxRules.PhaseLeft(_state);
                chips.Add(night ? WeatherType.Moon : WeatherType.Sun);
            }
            else if (c.HasOrders)
            {
                // Köylü Siparişleri: sepete sırada konacak havalar (ilki parlak).
                var order = SandboxRules.CurrentOrder(_state);
                _queueLabel.text = order == null ? "SİPARİŞ TAMAM" : $"SİPARİŞ {_state.OrderIndex + 1}/{c.Orders.Length}";
                if (order != null) for (int k = _state.Tubes[c.Basket].Count; k < order.Length && chips.Count < 3; k++) chips.Add(order[k]);
            }
            else if (c.Players > 1)
            {
                int p = SandboxRules.CurrentPlayer(_state);
                _queueLabel.text = $"{p + 1}. OYUNCU";
                chipColour = PlayerColors[p];
                for (int k = 0; k < SandboxRules.TurnMovesLeft(_state); k++) chips.Add(WeatherType.Sun);
                _queueBack.Top = Color.Lerp(PlayerColors[p], new Color(.06f, .16f, .25f), .55f); _queueBack.Bottom = Color.Lerp(PlayerColors[p], new Color(.04f, .1f, .17f), .7f);
            }
            _queueBack.SetAllDirty();
            for (int k = 0; k < 3; k++)
            {
                bool has = k < chips.Count;
                _queueChips[k].gameObject.SetActive(has);
                if (!has) continue;
                var col = chipColour ?? CloudContainerView.GetColor(chips[k]);
                if (k > 0 && chipColour == null) col = Color.Lerp(col, new Color(.1f, .2f, .3f), .35f);
                _queueChips[k].Top = col; _queueChips[k].Bottom = Color.Lerp(col, Color.black, .2f); _queueChips[k].SetAllDirty();
                _queueGlyphs[k].gameObject.SetActive(chipColour == null);
                if (chipColour == null) _queueGlyphs[k].SetElement(chips[k]);
            }
        }

        // Rozet: yazı yerine simge ve sayı (okuma bilmeyen de anlasın). En çok 3 öğe.
        public List<(SandboxIconKind kind, string num)> BadgeItems(int i, out bool urgent)
        {
            var c = _state.Config; var s = _state; urgent = false;
            var items = new List<(SandboxIconKind, string)>();
            if (i == c.Basket) items.Add((SandboxIconKind.Basket, null));
            if (c.Seal[i] >= 0 && !s.Open[i]) items.Add((SandboxIconKind.Lock, null));
            if (c.Thermo[i]) { int temp = SandboxRules.Temperature(s, i); items.Add((SandboxIconKind.Thermo, temp > 0 ? "+" + temp : temp.ToString())); }
            if (c.BreathStart[i] >= 0) items.Add((SandboxIconKind.Breath, s.Caps[i].ToString()));
            if (SandboxRules.IsFrost(s, i))
            {
                if (s.Iced[i]) items.Add((SandboxIconKind.Ice, null));
                else { int left = SandboxRules.FrostLimit - s.Timer[i]; items.Add((SandboxIconKind.Frost, left.ToString())); urgent |= left <= 1; }
            }
            if (c.Storm[i] > 0 && !s.Done[i]) { int left = Math.Max(0, c.Storm[i] - s.Moves); items.Add((SandboxIconKind.Storm, left.ToString())); urgent |= left <= 2; }
            if (c.Drip[i] >= 0) { int left = c.Every - s.Moves % c.Every; items.Add((SandboxIconKind.Drip, left.ToString())); urgent |= left == 1; }
            if (SandboxRules.IsDark(s, i)) items.Add((SandboxIconKind.Dark, null));
            if (c.Tornado[i]) items.Add((SandboxIconKind.Tornado, null));
            if (c.Drizzle[i]) items.Add((SandboxIconKind.Drizzle, "1"));
            if (c.Well[i]) items.Add((SandboxIconKind.Well, null));
            if (c.Thin[i]) items.Add((SandboxIconKind.Thin, "2"));
            if (c.Mirror[i]) items.Add((SandboxIconKind.Mirror, null));
            if (c.Mill[i]) items.Add((SandboxIconKind.Mill, null));
            if (c.Link[i] >= 0) items.Add((SandboxIconKind.Link, null));
            foreach (var pipe in c.Pipes) if (pipe[0] == i || pipe[1] == i) { items.Add((SandboxIconKind.Pipe, null)); break; }
            if (c.Echo[i]) items.Add((SandboxIconKind.Echo, null));
            if (items.Count > BadgeSlots) items.RemoveRange(BadgeSlots, items.Count - BadgeSlots);
            return items;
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
                // Bağ ve sağanak çizgileri kavisli: aradaki tüplerin üstünden geçmesin; sağanakta yön oku.
                if (c.Link[i] > i) _links.Add(TopOf(Body(i)) + Vector2.up * 2, TopOf(Body(c.Link[i])) + Vector2.up * 2, new Color(.62f, .93f, 1f, .85f), 3.5f, false, true);
                if (c.Drip[i] >= 0) _links.Add(TopOf(Body(i)) + Vector2.up * 2, TopOf(Body(c.Drip[i])) + Vector2.up * 2, new Color(.35f, .62f, 1f, .95f), 3.5f, true, true);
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
                _links.Add(TopOf(Body(e.From)) + Vector2.up * 24, TopOf(Body(e.To)) + Vector2.up * 24, new Color(.8f, .7f, 1f, .45f), 3f, true, true);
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

        // Bağlı rüzgâr, sağanak ve yankı aktarımı: havanın renginde, kavis üstünden giden damla.
        public void Ghost(int from, int to, WeatherType type)
        {
            if (from < 0 || to < 0 || from >= _views.Count || to >= _views.Count) return;
            _links.AddPacket(TopOf(Body(from)) + Vector2.up * 2, TopOf(Body(to)) + Vector2.up * 2, CloudContainerView.GetColor(type), true);
            Pulse(to, CloudContainerView.GetColor(type));
        }

        // Köylü Siparişleri: tamamlanan sipariş sepette bir an görünür, parlar, sonra sepet boşalır.
        public System.Collections.IEnumerator ShowDelivery(int i, WeatherType[] order)
        {
            if (i < 0 || i >= _views.Count) yield break;
            var gold = new Color(1f, .85f, .4f);
            _views[i].RestoreElements(order);
            Pulse(i, gold);
            yield return new WaitForSecondsRealtime(.55f);
            if (_state == null || i >= _views.Count || i >= _state.Tubes.Length) yield break;
            _views[i].RestoreElements(_state.Tubes[i]);
            Pulse(i, gold);
        }

        // Anlatımda dokunulacak tüpü gösteren halka.
        public void Tap(int i)
        {
            if (i < 0 || i >= _views.Count) return;
            var body = Body(i);
            _links.AddRing((TopOf(body) + BottomOf(body)) * .5f);
        }

        // Buhar yükselir, kum çöker: başlangıç dizilimden yerleşmiş hale adım adım (yalnızca görsel; durum değişmez).
        public System.Collections.IEnumerator Settle(int i, List<WeatherType> start, float stepSeconds = .11f)
        {
            if (i < 0 || i >= _views.Count) yield break;
            var t = new List<WeatherType>(start);
            int Rank(WeatherType w) => w == WeatherType.Sand ? 0 : w == WeatherType.Steam ? 2 : 1;
            _views[i].RestoreElements(t);
            yield return new WaitForSecondsRealtime(stepSeconds * 2);
            for (bool moved = true; moved;)
            {
                moved = false;
                for (int k = 0; k + 1 < t.Count; k++)
                {
                    if (Rank(t[k]) <= Rank(t[k + 1])) continue;
                    (t[k], t[k + 1]) = (t[k + 1], t[k]); moved = true;
                    if (_views.Count <= i) yield break;
                    _views[i].RestoreElements(t);
                    yield return new WaitForSecondsRealtime(stepSeconds);
                }
            }
            if (_state != null && i < _state.Tubes.Length) _views[i].RestoreElements(_state.Tubes[i]);
        }

        // Bölüm başı: buhar dipten, kum tepeden başlar ve yerine gider.
        public System.Collections.IEnumerator SettleOpening(float stepSeconds = .11f)
        {
            if (_state == null) yield break;
            var runs = new List<System.Collections.IEnumerator>();
            for (int i = 0; i < _state.Tubes.Length; i++)
            {
                var tube = _state.Tubes[i];
                if (!tube.Contains(WeatherType.Steam) && !tube.Contains(WeatherType.Sand)) continue;
                var start = tube.FindAll(w => w == WeatherType.Steam);
                start.AddRange(tube.FindAll(w => w != WeatherType.Steam && w != WeatherType.Sand));
                start.AddRange(tube.FindAll(w => w == WeatherType.Sand));
                runs.Add(Settle(i, start, stepSeconds));
            }
            if (runs.Count == 0) yield break;
            var running = new List<Coroutine>();
            foreach (var r in runs) running.Add(StartCoroutine(r));
            foreach (var c in running) yield return c;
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
        public const float PacketSeconds = .55f, RingSeconds = .6f;
        private readonly List<(Vector2 a, Vector2 b, Color c, float width, bool arrow, bool curved)> _segments = new();
        private readonly List<(Vector2 a, Vector2 b, Color c, float start, bool curved)> _packets = new();
        private readonly List<(Vector2 at, float start)> _rings = new();
        public void Clear() { _segments.Clear(); SetVerticesDirty(); }
        public void Add(Vector2 a, Vector2 b, Color c, float width = 3.5f, bool arrow = false, bool curved = false) => _segments.Add((a, b, c, width, arrow, curved));
        public void AddPacket(Vector2 a, Vector2 b, Color c, bool curved = false) { _packets.Add((a, b, c, Time.realtimeSinceStartup, curved)); SetVerticesDirty(); }
        public void AddRing(Vector2 at) { _rings.Add((at, Time.realtimeSinceStartup)); SetVerticesDirty(); }

        // Kavis: tüplerin üstünden, mesafeyle orantılı yükseklikte.
        public static Vector2 Along(Vector2 a, Vector2 b, float t, bool curved)
        {
            if (!curved) return Vector2.Lerp(a, b, t);
            var d = b - a;
            // Alt alta iki tüp: kavis yandan dolaşır, üstteki tüpün içinden geçmesin.
            var mid = Mathf.Abs(d.x) < Mathf.Abs(d.y) * .5f
                ? (a + b) * .5f + Vector2.left * Mathf.Clamp(d.magnitude * .7f, 40, 120)
                : (a + b) * .5f + Vector2.up * Mathf.Clamp(d.magnitude * .28f, 14, 60);
            float u = 1 - t; return u * u * a + 2 * u * t * mid + t * t * b;
        }

        private void Update()
        {
            if (_packets.Count == 0 && _rings.Count == 0) return;
            _packets.RemoveAll(p => Time.realtimeSinceStartup - p.start > PacketSeconds);
            _rings.RemoveAll(p => Time.realtimeSinceStartup - p.start > RingSeconds);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            Vector2 P(Vector2 v) => new(r.xMin + v.x, r.yMax + v.y);
            foreach (var (a, b, c, width, arrow, curved) in _segments)
            {
                const int steps = 16; var prev = a;
                for (int k = 1; k <= (curved ? steps : 1); k++) { var p = Along(a, b, k / (float)(curved ? steps : 1), curved); UIShapes.Line(vh, P(prev), P(p), width, c); prev = p; }
                if (!arrow || (b - a).sqrMagnitude < 1) continue;
                var before = Along(a, b, curved ? .9f : 0, curved);
                var d = (P(b) - P(before)).normalized; var n = new Vector2(-d.y, d.x);
                UIShapes.Line(vh, P(b), P(b) - d * 9 + n * 6, width, c);
                UIShapes.Line(vh, P(b), P(b) - d * 9 - n * 6, width, c);
            }
            foreach (var (a, b, c, start, curved) in _packets)
            {
                float t = Mathf.Clamp01((Time.realtimeSinceStartup - start) / PacketSeconds);
                var at = P(Along(a, b, Mathf.SmoothStep(0, 1, t), curved));
                UIShapes.Line(vh, at + Vector2.left * 5, at + Vector2.right * 5, 10, c);
            }
            foreach (var (pos, start) in _rings)
            {
                float t = Mathf.Clamp01((Time.realtimeSinceStartup - start) / RingSeconds), radius = 10 + 14 * t;
                var col = new Color(1f, .9f, .5f, 1 - t); var at = P(pos);
                for (int k = 0; k < 20; k++) UIShapes.Line(vh, at + new Vector2(Mathf.Cos(k * .314f), Mathf.Sin(k * .314f)) * radius, at + new Vector2(Mathf.Cos((k + 1) * .314f), Mathf.Sin((k + 1) * .314f)) * radius, 3, col);
            }
        }
    }
}

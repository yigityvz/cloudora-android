using System;
using System.Collections;
using System.Collections.Generic;
using Cloudora.Puzzle;
using Cloudora.Services;
using Cloudora.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudora.Sandbox
{
    // "Test Alanı": ana menüden açılan, ana ilerlemeden ayrı deneme alanı. 16 bölge x 5 bölüm.
    // Coin, can, reklam ve analitik yok; "Yeniden Dene" bedava. İlerleme PlayerPrefs'te (cloudora.sandbox.*), kayıt şemasına girmez.
    public sealed class SandboxScreen : MonoBehaviour
    {
        public const string PrefsPrefix = "cloudora.sandbox.";
        private static readonly Color Cyan = new(.62f, .93f, 1f), Violet = new(.72f, .6f, 1f), Amber = new(1f, .78f, .38f), Ice = new(.8f, .95f, 1f), Gold = new(1f, .85f, .4f);

        private CloudContainerView _prefab;
        private GameFeedbackService _feedback;
        private MoveAnimator _animator;
        private Action _onExit;
        private RectTransform _safe, _play, _list, _result;
        private SandboxBoardView _board;
        private AdaptiveBoardLayout _layout;
        private SandboxIntro _intro;
        private Text _title, _subtitle, _rule, _resultTitle, _resultDetail;
        private Button _undoButton;
        private GameObject _tiltRoot;
        private Text _tiltLabel;
        private Image _backdrop;
        private float _upsideDownSince = -1;
        private bool _tiltArmed = true;
        private RectTransform _resultButtons;
        private RectTransform _picker, _pickerButtons;
        private Text _pickerTitle, _pickerDetail;
        // Canlı Hava: hava elle seçilir (IWeatherSource; gerçek hava durumu servisi bu fazda yok). Ortak Gök: oyuncu sayısı.
        private readonly ManualWeatherSource _weather = new();
        private int _players = 2;
        private readonly Stack<SandboxState> _undo = new();
        private SandboxState _state;
        private int _region, _level, _selected = -1;
        private bool _busy, _over;

        public int Region => _region;
        public int Level => _level;
        public SandboxState State => _state;
        public SandboxBoardView Board => _board;
        public bool IsIntroOpen => _intro && _intro.IsOpen;
        public bool IsBusy => _busy;
        public ManualWeatherSource Weather => _weather;
        public int Players { get => _players; set => _players = Mathf.Clamp(value, 2, 4); }
        public bool IsPickerOpen => _picker && _picker.gameObject.activeSelf;
        public SandboxRegion CurrentRegion => SandboxCatalog.RegionIds[_region] == SandboxCatalog.LiveId ? SandboxCatalog.LiveRegion(_weather.Current) : SandboxCatalog.Region(_region);

        public static SandboxScreen Create(Canvas canvas, CloudContainerView prefab, GameFeedbackService feedback, Action onExit)
        {
            var host = new GameObject("TestAlani", typeof(RectTransform));
            var hr = (RectTransform)host.transform; hr.SetParent(canvas.transform, false);
            hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one; hr.offsetMin = hr.offsetMax = Vector2.zero;
            var s = host.AddComponent<SandboxScreen>();
            s._prefab = prefab; s._feedback = feedback; s._onExit = onExit;
            s._animator = host.AddComponent<MoveAnimator>();
            s.Build(hr);
            host.SetActive(false);
            return s;
        }

        private void Build(RectTransform host)
        {
            var back = new GameObject("Backdrop", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            back.transform.SetParent(host, false); back.color = DesignUI.C("#0d2a42"); _backdrop = back;
            var br = back.rectTransform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;

            var boardGo = new GameObject("Sandbox board", typeof(RectTransform), typeof(GridLayoutGroup));
            var boardRect = (RectTransform)boardGo.transform; boardRect.SetParent(host, false);
            _layout = boardGo.AddComponent<AdaptiveBoardLayout>();
            _layout.ReservedTop = AdaptiveBoardLayout.TutorialClearance;

            var safeGo = new GameObject("Sandbox safe area", typeof(RectTransform)); safeGo.transform.SetParent(host, false);
            SafeAreaFitter.Attach(safeGo); _safe = (RectTransform)safeGo.transform;
            BuildPlay();
            _board = SandboxBoardView.Attach(boardRect, _play);
            _board.QueueBelow = true;
            BuildResult();
            BuildPicker();
            BuildList();
            _intro = SandboxIntro.Create(_safe, _prefab, _animator);
        }

        private void BuildPlay()
        {
            _play = DesignUI.Screen(_safe, "Sandbox play");
            DesignUI.Label(_play, "TEST ALANI", 30, 26, 200, 18, 12, DesignUI.C("#c9b6ff"));
            DesignUI.SymbolButton(_play, "Close", 330, 21, 40, ShowList);
            _title = DesignUI.Label(_play, "", 30, 70, 330, 32, 24, null, TextAnchor.MiddleCenter);
            _subtitle = DesignUI.Label(_play, "", 30, 104, 330, 18, 12, DesignUI.Muted, TextAnchor.MiddleCenter);
            _rule = DesignUI.Label(_play, "", 28, 128, 334, 44, 12, DesignUI.White, TextAnchor.MiddleCenter);
            _rule.horizontalOverflow = HorizontalWrapMode.Wrap; _rule.raycastTarget = false;
            _title.raycastTarget = _subtitle.raycastTarget = false;

            var bar = DesignUI.Rect(_play, "Sandbox buttons", 0, 0, 350, 48);
            bar.anchorMin = bar.anchorMax = new Vector2(0, 0); bar.pivot = new Vector2(0, 0); bar.anchoredPosition = new Vector2(20, 26);
            _undoButton = DesignUI.Button(bar, "Geri Al", 0, 0, 82, 44, Undo);
            DesignUI.Button(bar, "Yeniden Dene", 89, 0, 118, 44, Retry);
            DesignUI.Button(bar, "Nasıl Oynanır?", 214, 0, 136, 44, () => _intro.Show(CurrentRegion, null));
            // Eğ: ekrandaki düğme (erişilebilirlik için zorunlu) ya da telefonu ters çevirmek.
            var tilt = DesignUI.Rect(_play, "Tilt", 0, 0, 130, 50);
            tilt.anchorMin = tilt.anchorMax = new Vector2(1, 0); tilt.pivot = new Vector2(1, 0); tilt.anchoredPosition = new Vector2(-20, 80);
            var tiltButton = DesignUI.Button(tilt, "Eğ", 0, 0, 130, 44, TryTilt, "gold");
            _tiltLabel = tiltButton.GetComponentInChildren<Text>();
            _tiltRoot = tilt.gameObject; _tiltRoot.SetActive(false);
        }

        private void BuildResult()
        {
            _result = DesignUI.Screen(_safe, "Sandbox result");
            DesignUI.Panel(_result, "Dim", 0, 0, 390, 1300, "#061725aa", "#061725aa", 0, "#00000000", 0);
            var card = DesignUI.Panel(_result, "Card", 30, 270, 330, 230);
            _resultTitle = DesignUI.Label(card.transform, "", 20, 22, 290, 34, 24, null, TextAnchor.MiddleCenter);
            _resultDetail = DesignUI.Label(card.transform, "", 20, 64, 290, 44, 13, DesignUI.Muted, TextAnchor.MiddleCenter);
            _resultDetail.horizontalOverflow = HorizontalWrapMode.Wrap;
            _resultButtons = DesignUI.Rect(card.transform, "Buttons", 20, 120, 290, 100);
            _result.gameObject.SetActive(false);
        }

        // Canlı Hava ve Ortak Gök: bölgeye girerken seçim kartı (büyük düğmeler; simge + kısa yazı).
        private void BuildPicker()
        {
            _picker = DesignUI.Screen(_safe, "Sandbox picker");
            DesignUI.Panel(_picker, "Dim", 0, 0, 390, 1300, "#061725cc", "#061725cc", 0, "#00000000", 0);
            var card = DesignUI.Panel(_picker, "Card", 24, 220, 342, 330);
            _pickerTitle = DesignUI.Label(card.transform, "", 16, 20, 310, 34, 24, null, TextAnchor.MiddleCenter);
            _pickerDetail = DesignUI.Label(card.transform, "", 16, 58, 310, 40, 13, DesignUI.Muted, TextAnchor.MiddleCenter);
            _pickerDetail.horizontalOverflow = HorizontalWrapMode.Wrap;
            _pickerButtons = DesignUI.Rect(card.transform, "Choices", 16, 108, 310, 150);
            DesignUI.Button(card.transform, "Vazgeç", 96, 268, 150, 44, ShowList);
            _picker.gameObject.SetActive(false);
        }

        private void OpenPicker(string title, string detail)
        {
            for (int i = _pickerButtons.childCount - 1; i >= 0; i--) DesignUI.Remove(_pickerButtons.GetChild(i).gameObject);
            _pickerTitle.text = title; _pickerDetail.text = detail;
            _list.gameObject.SetActive(false); _play.gameObject.SetActive(false); _result.gameObject.SetActive(false);
            _picker.gameObject.SetActive(true); _picker.SetAsLastSibling();
        }

        public void ShowWeatherPicker(int region, int level)
        {
            OpenPicker("Bugün hava nasıl?", "Seçtiğin hava tahtaya bildiğin bir kural ekler.");
            foreach (LiveWeather w in System.Enum.GetValues(typeof(LiveWeather)))
            {
                var weather = w; int k = (int)w;
                var b = DesignUI.Button(_pickerButtons, LiveWeatherInfo.Name(w), (k % 2) * 160, (k / 2) * 76, 150, 64, () => { _weather.Current = weather; StartLevel(region, level, true); }, k == (int)_weather.Current ? "gold" : "blue");
                b.name = "Weather " + LiveWeatherInfo.Name(w);
                var glyph = DesignUI.Rect(b.transform, "Glyph", 10, 16, 32, 32).gameObject.AddComponent<WeatherGlyph>(); glyph.raycastTarget = false;
                glyph.SetElement(LiveWeatherInfo.Glyph(w));
                b.GetComponentInChildren<Text>().rectTransform.anchoredPosition += new Vector2(20, 0); // yazı simgenin sağında
            }
        }

        public void ShowPlayerPicker(int region, int level)
        {
            OpenPicker("Kaç kişi oynayacak?", "Aynı telefonda sırayla oynarsınız. Her oyuncu 3 hamle yapar.");
            for (int count = 2; count <= 4; count++)
            {
                int players = count; float x = (count - 2) * 105;
                var b = DesignUI.Button(_pickerButtons, $"{count} Kişi", x, 0, 98, 64, () => { Players = players; StartLevel(region, level, true); }, count == _players ? "gold" : "blue");
                b.name = $"Players {count}";
                for (int p = 0; p < count; p++)
                {
                    var dot = DesignUI.Panel(_pickerButtons, "Player dot", x + 49 - count * 9 + p * 18, 76, 14, 14, "#ffffff", "#ffffff", 7, "#ffffff55", 1);
                    var col = SandboxBoardView.PlayerColors[p]; dot.Top = col; dot.Bottom = Color.Lerp(col, Color.black, .2f); dot.raycastTarget = false;
                }
            }
        }

        // Liste düğmesi: Canlı Hava'da önce hava, Ortak Gök'te önce oyuncu sayısı seçilir.
        public void Enter(int region, int level)
        {
            if (_busy) return;
            string id = SandboxCatalog.RegionIds[region];
            if (id == SandboxCatalog.LiveId) ShowWeatherPicker(region, level);
            else if (id == SandboxCatalog.CoopId) ShowPlayerPicker(region, level);
            else StartLevel(region, level, true);
        }

        private SandboxLevel PlayLevel(int region, int level)
        {
            string id = SandboxCatalog.RegionIds[region];
            if (id == SandboxCatalog.LiveId) return SandboxCatalog.LiveLevel(level, _weather.Current);
            var data = SandboxCatalog.Level(region, level);
            if (id != SandboxCatalog.CoopId) return data;
            return new SandboxLevel { Tubes = data.Tubes, Props = new SandboxProps { Players = _players }, Solution = data.Solution, Seed = data.Seed };
        }

        private void BuildList()
        {
            _list = DesignUI.Screen(_safe, "Sandbox list");
            DesignUI.Panel(_list, "Backdrop", 0, 0, 390, 1300, "#102f4b", "#0b2236", 0, "#102f4b", 0);
            DesignUI.Label(_list, "Test Alanı", 24, 22, 280, 40, 28);
            DesignUI.SymbolButton(_list, "Close", 330, 21, 40, Exit);
            var info = DesignUI.Label(_list, "Yeni mekanikleri tek tek dene. Ana oyunu ve ilerlemeni etkilemez; Yeniden Dene can harcamaz.", 24, 66, 342, 40, 12, DesignUI.Muted);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;

            var viewport = DesignUI.Rect(_list, "Viewport", 0, 116, 390, 700);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            var content = DesignUI.Rect(viewport, "Regions", 0, 0, 390, SandboxCatalog.RegionCount * 92 + 40);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
            _list.gameObject.AddComponent<SandboxListFit>().Viewport = viewport;
            RebuildList(content);
        }

        private void RebuildList(RectTransform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--) DesignUI.Remove(content.GetChild(i).gameObject);
            for (int r = 0; r < SandboxCatalog.RegionCount; r++)
            {
                int region = r;
                var meta = SandboxCatalog.Region(r);
                var card = DesignUI.Panel(content, "Region " + meta.Id, 20, 8 + r * 92, 350, 82, "#173f5c", "#0f2c44", 18);
                DesignUI.Label(card.transform, $"{r + 1}. {meta.Name}", 16, 10, 230, 24, 16);
                int done = 0;
                for (int l = 0; l < SandboxCatalog.LevelsPerRegion; l++)
                {
                    int level = l; bool finished = IsDone(r, l); if (finished) done++;
                    var b = DesignUI.Button(card.transform, (l + 1).ToString(), 16 + l * 50, 40, 42, 32, () => Enter(region, level), finished ? "green" : "blue");
                    b.name = $"Level {r + 1}-{l + 1}";
                }
                DesignUI.Label(card.transform, $"{done}/5", 270, 10, 64, 24, 13, done == 5 ? DesignUI.C("#7ae3c5") : DesignUI.Muted, TextAnchor.MiddleRight);
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ShowList();
        }

        public void ShowList()
        {
            if (_busy) return;
            _intro.Close();
            _board.Clear();
            _state = null;
            _play.gameObject.SetActive(false); _result.gameObject.SetActive(false); _picker.gameObject.SetActive(false);
            _list.gameObject.SetActive(true);
            RebuildList((RectTransform)_list.Find("Viewport/Regions"));
        }

        private void Exit()
        {
            ShowList();
            gameObject.SetActive(false);
            _onExit?.Invoke();
        }

        public static bool IsDone(int region, int level) => PlayerPrefs.GetInt($"{PrefsPrefix}{SandboxCatalog.RegionIds[region]}.{level + 1}", 0) == 1;
        private static void MarkDone(int region, int level) { PlayerPrefs.SetInt($"{PrefsPrefix}{SandboxCatalog.RegionIds[region]}.{level + 1}", 1); PlayerPrefs.Save(); }

        public void StartLevel(int region, int level, bool intro)
        {
            if (_busy) return;
            _region = region; _level = level; _selected = -1; _over = false;
            _undo.Clear();
            _state = SandboxRules.Create(PlayLevel(region, level));
            _list.gameObject.SetActive(false); _result.gameObject.SetActive(false); _picker.gameObject.SetActive(false); _play.gameObject.SetActive(true);
            _board.Build(_state, _prefab, OnTubeClicked);
            _layout.Configure(_state.Config.N, _state.Config.HasBreath ? SandboxRules.BreathMax : SandboxRules.Capacity);
            var meta = CurrentRegion;
            _title.text = meta.Name;
            _subtitle.text = $"Bölge {region + 1} - Bölüm {level + 1} / {SandboxCatalog.LevelsPerRegion}";
            RefreshRule();
            RefreshButtons();
            // Buhar/kum varsa bölüm başında yerine gider (anlatım açıksa kapanınca).
            if (intro) _intro.Show(meta, () => { if (_state != null) StartCoroutine(Opening()); });
            else StartCoroutine(Opening());
        }

        private IEnumerator Opening()
        {
            _busy = true; RefreshButtons();
            yield return _board.SettleOpening();
            _busy = false; RefreshButtons();
        }

        private void RefreshButtons()
        {
            _undoButton.interactable = _undo.Count > 0 && !_busy;
            bool tilts = _state != null && _state.Config.Tilts > 0;
            _tiltRoot.SetActive(tilts);
            if (tilts) _tiltLabel.text = $"Eğ ({_state.TiltsLeft})";
            // Gün Dönümü: gece arka plan koyulaşır.
            _backdrop.color = _state != null && _state.Config.DayEvery > 0 ? (SandboxRules.IsNight(_state) ? DesignUI.C("#050f1d") : DesignUI.C("#1d4a6b")) : DesignUI.C("#0d2a42");
        }

        public void TryTilt()
        {
            if (_busy || _over || _state == null || IsIntroOpen || !SandboxRules.CanTilt(_state)) return;
            StartCoroutine(PerformTilt());
        }

        private IEnumerator PerformTilt()
        {
            _busy = true; RefreshButtons();
            var before = _state.Clone();
            var r = SandboxRules.Tilt(_state);
            _undo.Push(before);
            _board.Sync();
            _feedback?.Move();
            for (int i = 0; i < _state.Config.N; i++) _board.Pulse(i, Amber);
            PlayEffects(r, 0);
            yield return Finish();
        }

        // Telefonu ters çevirmek: ivmeölçer y > 0,7 en az 0,3 saniye; yeniden eğmek için önce düz tutulmalı.
        private void Update()
        {
            if (_state == null || _state.Config.Tilts <= 0) return;
            var acc = UnityEngine.InputSystem.Accelerometer.current;
            if (acc == null) return;
            if (!acc.enabled) UnityEngine.InputSystem.InputSystem.EnableDevice(acc);
            float y = acc.acceleration.ReadValue().y;
            if (y < .3f) { _tiltArmed = true; _upsideDownSince = -1; return; }
            if (y <= .7f || !_tiltArmed) return;
            if (_upsideDownSince < 0) _upsideDownSince = Time.unscaledTime;
            else if (Time.unscaledTime - _upsideDownSince >= .3f) { _tiltArmed = false; _upsideDownSince = -1; TryTilt(); }
        }

        private void RefreshRule()
        {
            _rule.color = DesignUI.White;
            if (_state != null && _state.Pending) _rule.text = "Bültenden hava düştü: parlayan tüplerden birine dokunup yerini seç.";
            else if (_state != null && _state.Config.Players > 1)
            {
                // Ortak Gök: sıra kimdeyse onun renginde yazılır.
                int p = SandboxRules.CurrentPlayer(_state);
                _rule.text = $"Sıra {p + 1}. oyuncuda: {SandboxRules.TurnMovesLeft(_state)} hamlen var.";
                _rule.color = SandboxBoardView.PlayerColors[p];
            }
            else _rule.text = CurrentRegion.Rule;
        }

        public void OnTubeClicked(int i)
        {
            if (_busy || _over || _state == null || IsIntroOpen || i < 0 || i >= _board.Views.Count) return;
            var views = _board.Views;
            if (_state.Pending)
            {
                if (SandboxRules.CanPlace(_state, i)) StartCoroutine(PerformPlace(i));
                else { views[i].PlayInvalidFeedback(); _feedback?.Invalid(); }
                return;
            }
            if (_selected < 0)
            {
                if (_state.Tubes[i].Count == 0 || SandboxRules.Locked(_state, i)) { if (SandboxRules.Locked(_state, i)) { views[i].PlayInvalidFeedback(); _feedback?.Invalid(); } return; }
                Select(i); return;
            }
            if (i == _selected) { Deselect(); return; }
            int count = SandboxRules.CanMove(_state, _selected, i);
            if (count == 0)
            {
                views[i].PlayInvalidFeedback(); _feedback?.Invalid();
                Deselect();
                if (_state.Tubes[i].Count > 0 && !SandboxRules.Locked(_state, i)) Select(i);
                return;
            }
            StartCoroutine(PerformMove(_selected, i, count));
        }

        private void Select(int i) { _selected = i; _board.Views[i].SetSelected(true); _feedback?.Select(); }
        private void Deselect() { if (_selected >= 0 && _selected < _board.Views.Count) _board.Views[_selected].SetSelected(false); _selected = -1; }

        private IEnumerator PerformMove(int a, int b, int count)
        {
            _busy = true; RefreshButtons();
            var views = _board.Views;
            var before = _state.Clone();
            var type = _state.Tubes[a][_state.Tubes[a].Count - 1];
            views[a].SetSelected(false); _selected = -1;
            yield return _animator.Animate(views[a], views[b], type, count);
            var wasComplete = new bool[_state.Config.N];
            for (int i = 0; i < wasComplete.Length; i++) wasComplete[i] = SandboxRules.Complete(_state, i);
            var r = SandboxRules.Move(_state, a, b);
            _undo.Push(before);
            _board.Sync();
            _feedback?.Move();
            PlayEffects(r, b);
            if (r.Delivered >= 0) yield return _board.ShowDelivery(_state.Config.Basket, _state.Config.Orders[r.Delivered]);
            if (_state.Config.Players > 1 && SandboxRules.CurrentPlayer(before) != SandboxRules.CurrentPlayer(_state))
                for (int i = 0; i < _state.Config.N; i++) _board.Pulse(i, SandboxBoardView.PlayerColors[SandboxRules.CurrentPlayer(_state)]);
            var naive = NaivePour(before, a, b, count, type);
            if (naive != null) yield return _board.Settle(b, naive);
            for (int i = 0; i < wasComplete.Length; i++)
                if (!wasComplete[i] && SandboxRules.Complete(_state, i)) { views[i].PlaySolvedFeedback(); _feedback?.Solved(); }
            yield return Finish();
        }

        // Bülten yerleştirmesi: ayrı hamle türü, Geri Al'a girer.
        private IEnumerator PerformPlace(int i)
        {
            _busy = true; RefreshButtons();
            var before = _state.Clone();
            var wasComplete = new bool[_state.Config.N];
            for (int k = 0; k < wasComplete.Length; k++) wasComplete[k] = SandboxRules.Complete(_state, k);
            var r = SandboxRules.Place(_state, i);
            _undo.Push(before);
            _board.Sync();
            _feedback?.Move();
            PlayEffects(r, i);
            _board.Pulse(i, new Color(1f, .84f, .36f));
            for (int k = 0; k < wasComplete.Length; k++)
                if (!wasComplete[k] && SandboxRules.Complete(_state, k)) { _board.Views[k].PlaySolvedFeedback(); _feedback?.Solved(); }
            yield return Finish();
        }

        private IEnumerator Finish()
        {
            RefreshRule();
            if (SandboxRules.Solved(_state))
            {
                _over = true; MarkDone(_region, _level);
                yield return new WaitForSecondsRealtime(VesselCompletionFlourish.ResultDelay);
                _feedback?.Complete();
                ShowWin();
            }
            else if (_state.Failed) { _over = true; ShowFail("Fırtınaya yetişemedin", "Şimşek rozetli bulut, rozetteki hamle bitmeden tamamlanmalı."); }
            else if (!HasLegalMove(_state)) { _over = true; ShowFail("Hamle kalmadı", "Geri Al ile önceki duruma dönebilir ya da bölümü yeniden deneyebilirsin."); }
            _busy = false; RefreshButtons();
        }

        // Kum/buhar içeren döküm: önce havanın üste konduğu hali gösterip yerine kaydırmak için (yalnızca görsel).
        public List<WeatherType> NaivePour(SandboxState before, int a, int b, int count, WeatherType type)
        {
            var final = _state.Tubes[b];
            if (!final.Contains(WeatherType.Sand) && !final.Contains(WeatherType.Steam)) return null;
            var naive = new List<WeatherType>(before.Tubes[b]);
            for (int i = 0; i < count; i++) naive.Add(type);
            var settled = new List<WeatherType>(naive); SandboxRules.Settle(settled);
            if (settled.Count != final.Count) return null;
            for (int i = 0; i < settled.Count; i++) if (settled[i] != final[i]) return null;
            for (int i = 0; i < naive.Count; i++) if (naive[i] != final[i]) return naive;
            return null;
        }

        public void PlayEffects(SandboxMoveResult r, int target)
        {
            if (r.Linked >= 0 && r.From >= 0 && _state.Tubes[target].Count > 0) _board.Ghost(r.Linked, target, _state.Tubes[target][_state.Tubes[target].Count - 1]);
            if (r.Mirrored) _board.Pulse(target, Violet);
            foreach (int i in r.Shuffled) _board.Pulse(i, Amber);
            foreach (int i in r.Milled) _board.Pulse(i, Amber);
            foreach (int i in r.Dripped) { int tg = _state.Config.Drip[i]; if (_state.Tubes[tg].Count > 0) _board.Ghost(i, tg, _state.Tubes[tg][_state.Tubes[tg].Count - 1]); }
            foreach (int i in r.Iced) _board.Pulse(i, Ice);
            foreach (int i in r.Thawed) _board.Pulse(i, Ice);
            foreach (int i in r.Opened) _board.Pulse(i, Gold);
            foreach (var (from, to, type) in r.Flows) _board.Flow(from, to, type);
            foreach (var (from, to, _) in r.Echoed) if (_state.Tubes[to].Count > 0) _board.Ghost(from, to, _state.Tubes[to][_state.Tubes[to].Count - 1]);
            if (r.Reacted) _board.Pulse(target, Ice);
            foreach (int i in r.Thermo) _board.Pulse(i, Ice);
            foreach (int i in r.Struck) _board.Pulse(i, Gold);
            if (r.Rainbow >= 0) _board.Pulse(r.Rainbow, new Color(.95f, .55f, .78f));
            if (r.Breathed >= 0) _board.Pulse(r.Breathed, r.BreathDelta > 0 ? Cyan : Amber);
            foreach (int i in r.SeasonDone) _board.Pulse(i, Gold);
            if (r.Shifted)
                for (int i = 0; i < _state.Config.N; i++)
                {
                    int to = (i + 1) % _state.Config.N; var t = _state.Tubes[to];
                    if (t.Count > 0) _board.Ghost(i, to, t[t.Count - 1]);
                }
        }

        public static bool HasLegalMove(SandboxState s)
        {
            if (SandboxRules.CanTilt(s)) return true;
            for (int b = 0; b < s.Config.N; b++)
            {
                if (SandboxRules.CanPlace(s, b)) return true;
                for (int a = 0; a < s.Config.N; a++) if (SandboxRules.CanMove(s, a, b) > 0) return true;
            }
            return false;
        }

        public void Undo()
        {
            if (_busy || _undo.Count == 0) return;
            Deselect();
            _state = _undo.Pop(); _over = false;
            _board.SetState(_state);
            RefreshRule();
            _result.gameObject.SetActive(false);
            RefreshButtons();
        }

        public void Retry() { if (!_busy) StartLevel(_region, _level, false); }

        private void ShowWin()
        {
            bool lastLevel = _level == SandboxCatalog.LevelsPerRegion - 1, lastRegion = _region == SandboxCatalog.RegionCount - 1;
            string detail = lastLevel ? (lastRegion ? "Bütün bölgeleri denedin. Teşekkürler!" : "Bu bölge bitti. Sıradaki mekaniğe geç.") : $"{CurrentRegion.Name}: {_level + 1}. bölüm çözüldü.";
            if (_state.Config.Players > 1)
            {
                // Ortak Gök: birlikte kazanılır; kim kaç tüp tamamladı gösterilir, kazanan seçilmez (Efe'nin kararı).
                var parts = new List<string>();
                for (int p = 0; p < _state.Config.Players; p++) parts.Add($"{p + 1}. oyuncu {_state.Scores[p]}");
                detail = "Birlikte kazandınız! Tamamlanan tüpler: " + string.Join(", ", parts) + ".";
            }
            Result(_state.Config.Players > 1 ? "Birlikte başardınız!" : "Bölüm tamam!", detail);
            if (!lastLevel) ResultButton("Sonraki Bölüm", 0, () => StartLevel(_region, _level + 1, false), "gold");
            else if (!lastRegion) ResultButton("Sonraki Bölge", 0, () => Enter(_region + 1, 0), "gold");
            ResultButton("Bölgeler", 1, ShowList, "blue");
        }

        private void ShowFail(string title, string detail)
        {
            Result(title, detail);
            ResultButton("Yeniden Dene", 0, Retry, "gold");
            if (_undo.Count > 0) ResultButton("Geri Al", 1, Undo, "blue");
            else ResultButton("Bölgeler", 1, ShowList, "blue");
        }

        private void Result(string title, string detail)
        {
            for (int i = _resultButtons.childCount - 1; i >= 0; i--) DesignUI.Remove(_resultButtons.GetChild(i).gameObject);
            _resultTitle.text = title; _resultDetail.text = detail;
            _result.gameObject.SetActive(true); _result.SetAsLastSibling();
        }

        private void ResultButton(string title, int row, Action action, string style) =>
            DesignUI.Button(_resultButtons, title, 0, row * 52, 290, 44, action, style);
    }

    // Liste görünümünün yüksekliğini ekrana uydurur (DesignScreenFit ekranı uzatır/kısaltır).
    public sealed class SandboxListFit : MonoBehaviour
    {
        public RectTransform Viewport;
        private void LateUpdate()
        {
            if (!Viewport) return;
            float h = ((RectTransform)transform).rect.height;
            Viewport.sizeDelta = new Vector2(390, Mathf.Max(200, h - 116 - 16));
        }
    }
}

using System;
using System.Collections;
using Cloudora.Puzzle;
using Cloudora.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudora.Sandbox
{
    // Bölge anlatımı: küçük bir tahtada hamleler kendi kendine oynar (Cloudora_v4.5.0_Sunum.html'deki IntroDemo akışı).
    // Yapılamayan hamlede bulut sallanır; bitince baştan başlar. "Anladım, Oynayalım!" ile kapanır. Karma: yalnızca yazı.
    public sealed class SandboxIntro : MonoBehaviour
    {
        // Yavaş tempo: okuma bilmeyen çocuk da yaşlı oyuncu da her adımı izleyebilsin.
        public const float StartSeconds = 2.8f, SelectSeconds = .9f, StepSeconds = 3.2f, LoopSeconds = 1.8f;
        private CloudContainerView _prefab;
        private MoveAnimator _animator;
        private RectTransform _root, _card, _boardRect;
        private Text _title, _rule, _caption;
        private GameObject _restart;
        private SandboxBoardView _board;
        private Coroutine _routine;
        private SandboxRegion _region;
        private Action _onClose;

        public bool IsOpen => _root && _root.gameObject.activeSelf;
        public string Caption => _caption ? _caption.text : "";
        public SandboxBoardView Board => _board;

        public static SandboxIntro Create(RectTransform parent, CloudContainerView prefab, MoveAnimator animator)
        {
            var root = DesignUI.Screen(parent, "Sandbox intro");
            var intro = root.gameObject.AddComponent<SandboxIntro>();
            intro._root = root; intro._prefab = prefab; intro._animator = animator;
            DesignUI.Panel(root, "Dim", 0, 0, 390, 1300, "#061725cc", "#061725cc", 0, "#00000000", 0);
            intro._card = DesignUI.Panel(root, "Card", 18, 90, 354, 566).rectTransform;
            intro._title = DesignUI.Label(intro._card, "", 20, 18, 314, 32, 24, null, TextAnchor.MiddleCenter);
            intro._rule = DesignUI.Label(intro._card, "", 20, 54, 314, 54, 13, DesignUI.Muted, TextAnchor.MiddleCenter);
            intro._rule.horizontalOverflow = HorizontalWrapMode.Wrap;

            var boardGo = new GameObject("Intro board", typeof(RectTransform), typeof(GridLayoutGroup));
            intro._boardRect = (RectTransform)boardGo.transform; intro._boardRect.SetParent(intro._card, false);
            intro._boardRect.anchorMin = intro._boardRect.anchorMax = new Vector2(0, 1); intro._boardRect.pivot = new Vector2(.5f, 1);
            intro._boardRect.anchoredPosition = new Vector2(177, -138); intro._boardRect.sizeDelta = new Vector2(320, 250);
            var grid = boardGo.GetComponent<GridLayoutGroup>(); grid.childAlignment = TextAnchor.MiddleCenter;
            intro._board = SandboxBoardView.Attach(intro._boardRect, intro._card);

            var captionPanel = DesignUI.Panel(intro._card, "Caption", 18, 404, 318, 76, "#0a2536", "#0a2536", 16, "#b6dde233", 1);
            intro._caption = DesignUI.Label(captionPanel.transform, "", 12, 6, 294, 64, 16, DesignUI.White, TextAnchor.MiddleCenter);
            intro._caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Düğme ve gölgesi birlikte gizlensin diye kapsayıcıda.
            var restart = DesignUI.Rect(intro._card, "Restart", 18, 500, 110, 52);
            DesignUI.Button(restart, "Baştan", 0, 0, 110, 46, () => intro.Restart());
            intro._restart = restart.gameObject;
            DesignUI.Button(intro._card, "Anladım, Oynayalım!", 136, 500, 200, 46, intro.Close, "gold");
            root.gameObject.SetActive(false);
            return intro;
        }

        public void Show(SandboxRegion region, Action onClose)
        {
            _region = region; _onClose = onClose;
            _root.gameObject.SetActive(true); _root.SetAsLastSibling();
            _title.text = region.Name; _rule.text = region.Rule;
            bool animated = region.Demo != null;
            _boardRect.gameObject.SetActive(true); _restart.SetActive(animated);
            if (animated) Restart();
            else
            {
                // Karma: anlatım yazılı, ama okumayan da görsün diye 1. bölümün tahtası rozetleriyle durur.
                StopRoutine();
                int index = System.Array.IndexOf(SandboxCatalog.RegionIds, region.Id);
                var s = SandboxRules.Create(SandboxCatalog.Level(index, 0));
                LayoutBoard(s.Config.N); _board.Build(s, _prefab, null);
                _caption.text = region.Start;
            }
        }

        public void Restart()
        {
            StopRoutine();
            if (_region?.Demo == null || !isActiveAndEnabled) return;
            _routine = StartCoroutine(Play());
        }

        public void Close()
        {
            StopRoutine();
            if (_board) _board.Clear();
            if (_root) _root.gameObject.SetActive(false);
            var close = _onClose; _onClose = null; close?.Invoke();
        }

        private void StopRoutine() { if (_routine != null) StopCoroutine(_routine); _routine = null; }

        private void LayoutBoard(int count)
        {
            var grid = _boardRect.GetComponent<GridLayoutGroup>();
            float gap = 8, width = Mathf.Min(46, (320 - gap * (count - 1)) / count);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = count;
            grid.cellSize = new Vector2(width, Mathf.Min(170, width * 3.4f)); grid.spacing = new Vector2(gap, 0);
        }

        private IEnumerator Play()
        {
            while (true)
            {
                var s = SandboxRules.Create(_region.Demo);
                LayoutBoard(s.Config.N);
                _board.Build(s, _prefab, null);
                _caption.text = _region.Start;
                yield return _board.SettleOpening(.16f);
                yield return new WaitForSecondsRealtime(StartSeconds);
                for (int k = 0; k < _region.Steps.Length; k++)
                {
                    var step = _region.Steps[k];
                    var views = _board.Views;
                    bool place = step.From < 0; // bülten yerleştirmesi: seçili kaynak yok
                    if (!place)
                    {
                        _board.Tap(step.From);
                        views[step.From].SetSelected(true);
                        yield return new WaitForSecondsRealtime(SelectSeconds);
                        views[step.From].SetSelected(false);
                    }
                    else yield return new WaitForSecondsRealtime(SelectSeconds);
                    if (step.From == SandboxRules.TiltMove)
                    {
                        // Eğ: bütün dolmamış tüpler ters döner.
                        SandboxRules.Apply(s, step.From, step.To);
                        _board.Sync();
                        for (int i = 0; i < s.Config.N; i++) _board.Pulse(i, new Color(1f, .78f, .38f));
                        _caption.text = $"{k + 1}/{_region.Steps.Length}  {step.Text}";
                        yield return new WaitForSecondsRealtime(StepSeconds);
                        continue;
                    }
                    _board.Tap(step.To);
                    if (step.Try) views[step.To].PlayInvalidFeedback();
                    else
                    {
                        var beforeTo = new System.Collections.Generic.List<WeatherType>(s.Tubes[step.To]);
                        int moving = place ? 1 : SandboxRules.CanMove(s, step.From, step.To);
                        var movingType = place ? s.Config.Queue[s.QueueIndex] : s.Tubes[step.From][s.Tubes[step.From].Count - 1];
                        var was = new bool[s.Config.N];
                        for (int i = 0; i < was.Length; i++) was[i] = SandboxRules.Complete(s, i);
                        if (!place && _animator)
                        {
                            int count = SandboxRules.CanMove(s, step.From, step.To);
                            var type = s.Tubes[step.From][s.Tubes[step.From].Count - 1];
                            yield return _animator.Animate(views[step.From], views[step.To], type, count);
                        }
                        var r = SandboxRules.Apply(s, step.From, step.To);
                        _board.Sync();
                        if (r != null)
                        {
                            if (r.Mirrored) _board.Pulse(step.To, new Color(.72f, .6f, 1f));
                            foreach (int i in r.Shuffled) _board.Pulse(i, new Color(1f, .78f, .38f));
                            foreach (int i in r.Milled) _board.Pulse(i, new Color(1f, .78f, .38f));
                            if (r.Linked >= 0) _board.Pulse(r.Linked, new Color(.62f, .93f, 1f));
                            foreach (int i in r.Dripped) _board.Pulse(i, new Color(.62f, .93f, 1f));
                            foreach (var (from, to, type) in r.Flows) _board.Flow(from, to, type);
                            foreach (var (from, to, _) in r.Echoed) { _board.Pulse(from, new Color(.72f, .6f, 1f)); _board.Pulse(to, new Color(.72f, .6f, 1f)); }
                            if (r.Reacted) _board.Pulse(step.To, new Color(.8f, .95f, 1f));
                            foreach (int i in r.Thermo) _board.Pulse(i, new Color(.8f, .95f, 1f));
                            foreach (int i in r.Struck) _board.Pulse(i, new Color(1f, .85f, .4f));
                            if (r.Rainbow >= 0) _board.Pulse(r.Rainbow, new Color(.95f, .55f, .78f));
                            if (r.Breathed >= 0) _board.Pulse(r.Breathed, new Color(.62f, .93f, 1f));
                            foreach (int i in r.SeasonDone) _board.Pulse(i, new Color(1f, .85f, .4f));
                            if (r.Shifted) for (int i = 0; i < s.Config.N; i++) { int to = (i + 1) % s.Config.N; if (s.Tubes[to].Count > 0) _board.Ghost(i, to, s.Tubes[to][s.Tubes[to].Count - 1]); }
                            if (place) _board.Pulse(step.To, new Color(1f, .84f, .36f));
                            if (r.Delivered >= 0) yield return _board.ShowDelivery(s.Config.Basket, s.Config.Orders[r.Delivered]);
                            // Kum dibe kayarak iner, buhar yukarı süzülür.
                            var final = s.Tubes[step.To];
                            if (final.Contains(WeatherType.Sand) || final.Contains(WeatherType.Steam))
                            {
                                for (int i = 0; i < moving; i++) beforeTo.Add(movingType);
                                if (beforeTo.Count == final.Count) yield return _board.Settle(step.To, beforeTo, .16f);
                            }
                        }
                        for (int i = 0; i < was.Length; i++) if (!was[i] && SandboxRules.Complete(s, i)) views[i].PlaySolvedFeedback();
                    }
                    _caption.text = $"{k + 1}/{_region.Steps.Length}  {step.Text}";
                    yield return new WaitForSecondsRealtime(StepSeconds);
                }
                _caption.text = "Bir daha izleyelim. Baştan başlıyor...";
                yield return new WaitForSecondsRealtime(LoopSeconds);
            }
        }
    }
}

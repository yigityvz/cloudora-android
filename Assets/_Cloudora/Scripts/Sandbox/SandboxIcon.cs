using Cloudora.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudora.Sandbox
{
    // Test Alanı rozet simgeleri: okuma bilmeyen çocuk da tanısın diye yazı yerine çizgi simge (24 birimlik ızgara).
    public enum SandboxIconKind { None, Lock, Frost, Ice, Storm, Drip, Dark, Tornado, Drizzle, Well, Thin, Mirror, Mill, Link, Pipe, Echo, Thermo, Breath, Basket }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SandboxIcon : MaskableGraphic
    {
        public SandboxIconKind Kind;
        private Vector2 _center;
        private float _scale, _stroke;

        public void SetKind(SandboxIconKind kind)
        {
            if (Kind == kind) return;
            Kind = kind; SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect; float side = Mathf.Min(r.width, r.height); if (side <= 0) return;
            _center = r.center; _scale = side / 24f; _stroke = 2.1f * _scale;
            switch (Kind)
            {
                case SandboxIconKind.Lock:
                    Arc(new Vector2(0, 2), 5, 0, Mathf.PI, vh); L(vh, -5, 2, -5, -1); L(vh, 5, 2, 5, -1);
                    Box(vh, -7.5f, -10, 7.5f, -1); L(vh, 0, -4, 0, -7);
                    break;
                case SandboxIconKind.Frost:
                    for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var d = Dir(a); var n = new Vector2(-d.y, d.x); L(vh, Vector2.zero, d * 9); L(vh, d * 5, d * 7 + n * 2.4f); L(vh, d * 5, d * 7 - n * 2.4f); }
                    break;
                case SandboxIconKind.Ice:
                    Box(vh, -8, -8, 8, 8); L(vh, -4, 4, 0, 4); L(vh, -4, 4, -4, 0);
                    break;
                case SandboxIconKind.Storm:
                    L(vh, 2, 10, -5, 0); L(vh, -5, 0, 1, 0); L(vh, 1, 0, -2, -10); L(vh, -2, -10, 6, 2); L(vh, 6, 2, 0, 2); L(vh, 0, 2, 2, 10);
                    break;
                case SandboxIconKind.Drip:
                    Arc(new Vector2(-3, 4), 4, 0, Mathf.PI, vh); Arc(new Vector2(3, 5), 5, 0, Mathf.PI, vh); L(vh, -7, 4, 8, 4);
                    Drop(vh, new Vector2(-3, -5), 3.2f); Drop(vh, new Vector2(4, -6), 3.2f);
                    break;
                case SandboxIconKind.Dark:
                    for (float y = -6; y <= 4; y += 2.5f) L(vh, -8, y, 8, y);
                    Arc(new Vector2(-3, 4), 5, 0, Mathf.PI, vh); Arc(new Vector2(4, 4), 4, 0, Mathf.PI, vh);
                    break;
                case SandboxIconKind.Tornado:
                    L(vh, -9, 8, 9, 8); L(vh, -6, 4, 7, 4); L(vh, -4, 0, 4, 0); L(vh, -1, -4, 3, -4); L(vh, 0, -8, 2, -8);
                    break;
                case SandboxIconKind.Drizzle:
                    Drop(vh, new Vector2(0, -1), 6);
                    break;
                case SandboxIconKind.Well:
                    L(vh, 0, 10, 0, -1); L(vh, 0, -1, -4, 3); L(vh, 0, -1, 4, 3);
                    L(vh, -8, 2, -8, -9); L(vh, -8, -9, 8, -9); L(vh, 8, -9, 8, 2);
                    break;
                case SandboxIconKind.Thin:
                    Box(vh, -5, -10, 5, 10); for (float y = 2; y <= 8; y += 3) L(vh, -5, y, 5, y + 2);
                    break;
                case SandboxIconKind.Mirror:
                    L(vh, -4, -9, -4, 9); L(vh, -4, 9, -8, 5); L(vh, -4, 9, 0, 5);
                    L(vh, 4, 9, 4, -9); L(vh, 4, -9, 0, -5); L(vh, 4, -9, 8, -5);
                    break;
                case SandboxIconKind.Mill:
                    Arc(Vector2.zero, 8, .4f, Mathf.PI * 1.8f, vh);
                    var tip = Dir(.4f) * 8; L(vh, tip, tip + new Vector2(-4.5f, .5f)); L(vh, tip, tip + new Vector2(.5f, 4.5f));
                    break;
                case SandboxIconKind.Link:
                    Box(vh, -10, -3.5f, 0, 3.5f); Box(vh, 0, -3.5f, 10, 3.5f);
                    break;
                case SandboxIconKind.Pipe:
                    L(vh, -8, 9, -8, -4); L(vh, 8, 9, 8, -4); Arc(new Vector2(0, -4), 8, Mathf.PI, Mathf.PI * 2, vh);
                    L(vh, -4, 9, -4, -4); L(vh, 4, 9, 4, -4); Arc(new Vector2(0, -4), 4, Mathf.PI, Mathf.PI * 2, vh);
                    break;
                case SandboxIconKind.Thermo:
                    Arc(new Vector2(0, -6), 4.5f, 0, Mathf.PI * 2, vh); L(vh, -2.2f, -2, -2.2f, 9); L(vh, 2.2f, -2, 2.2f, 9); Arc(new Vector2(0, 9), 2.2f, 0, Mathf.PI, vh);
                    break;
                case SandboxIconKind.Breath:
                    Box(vh, -4, -5, 4, 5); L(vh, 0, 7, 0, 11); L(vh, 0, 11, -2.5f, 8.5f); L(vh, 0, 11, 2.5f, 8.5f);
                    L(vh, 0, -7, 0, -11); L(vh, 0, -11, -2.5f, -8.5f); L(vh, 0, -11, 2.5f, -8.5f);
                    break;
                case SandboxIconKind.Basket:
                    L(vh, -9, 2, 9, 2); L(vh, -9, 2, -6, -9); L(vh, 9, 2, 6, -9); L(vh, -6, -9, 6, -9);
                    L(vh, -3, 2, -2, -9); L(vh, 3, 2, 2, -9); Arc(new Vector2(0, 2), 6, 0, Mathf.PI, vh);
                    break;
                case SandboxIconKind.Echo:
                    Arc(new Vector2(-6, 0), 4, -1f, 1f, vh); Arc(new Vector2(-6, 0), 9, -.9f, .9f, vh); Arc(new Vector2(-6, 0), 14, -.8f, .8f, vh);
                    break;
            }
        }

        private static Vector2 Dir(float a) => new(Mathf.Cos(a), Mathf.Sin(a));
        private Vector2 P(Vector2 p) => _center + p * _scale;
        private void L(VertexHelper vh, float ax, float ay, float bx, float by) => L(vh, new Vector2(ax, ay), new Vector2(bx, by));
        private void L(VertexHelper vh, Vector2 a, Vector2 b) => UIShapes.Line(vh, P(a), P(b), _stroke, color);
        private void Box(VertexHelper vh, float x0, float y0, float x1, float y1) { L(vh, x0, y0, x1, y0); L(vh, x1, y0, x1, y1); L(vh, x1, y1, x0, y1); L(vh, x0, y1, x0, y0); }
        private void Arc(Vector2 c, float radius, float from, float to, VertexHelper vh)
        {
            const int steps = 14; var prev = c + Dir(from) * radius;
            for (int i = 1; i <= steps; i++) { var p = c + Dir(Mathf.Lerp(from, to, i / (float)steps)) * radius; L(vh, prev, p); prev = p; }
        }
        private void Drop(VertexHelper vh, Vector2 c, float r)
        {
            var top = c + new Vector2(0, r * 1.5f); var prev = top;
            for (int i = 1; i <= 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2; float x = Mathf.Sin(a) * r * .8f, y = Mathf.Cos(a) * r;
                if (y > 0) x *= 1 - y / r * .85f;
                var p = c + new Vector2(x, y * (y > 0 ? 1.5f : 1f)); L(vh, prev, p); prev = p;
            }
        }
    }
}

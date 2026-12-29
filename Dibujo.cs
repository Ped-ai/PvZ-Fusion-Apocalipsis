using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace Apocalipsis
{
    /// Todas las imágenes del mod se dibujan por código, sin archivos aparte.
    static class Dibujo
    {
        static Sprite Hacer(int w, int h, Func<int, int, Color32> f, float ppu = 100, Vector4 borde = default)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(new Il2CppStructArray<Color32>(px));
            t.Apply(false, false);
            var s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(.5f, .5f), ppu, 0, SpriteMeshType.FullRect, borde);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }
        static byte B(float v) => (byte)Math.Max(0, Math.Min(255, v));

        static Sprite panel, marco, rayo, meteoro, logo;

        // Rectángulo redondeado blanco que se tiñe y se estira (9 trozos).
        static float Borde(int x, int y, int n, float r)
        {
            float dx = Math.Max(0, Math.Max(r - x - .5f, x + .5f - (n - r))), dy = Math.Max(0, Math.Max(r - y - .5f, y + .5f - (n - r)));
            float fuera = (float)Math.Sqrt(dx * dx + dy * dy) - r;
            float lado = -Math.Min(Math.Min(x + .5f, n - x - .5f), Math.Min(y + .5f, n - y - .5f));
            return Math.Max(fuera, lado); // negativo: dentro
        }
        public static Sprite Panel() => panel ??= Hacer(64, 64, (x, y) => new Color32(255, 255, 255, B(255 * (.5f - Borde(x, y, 64, 20)))), 100, new Vector4(24, 24, 24, 24));
        public static Sprite Marco() => marco ??= Hacer(64, 64, (x, y) =>
        {
            float d = Borde(x, y, 64, 20);
            return new Color32(255, 255, 255, B(255 * Math.Min(.5f - d, d + 6.5f)));
        }, 100, new Vector4(24, 24, 24, 24));

        public static Sprite Rayo()
        {
            if (rayo) return rayo;
            var azar = new System.Random(5);
            const int W = 160, H = 720;
            var centro = new float[H];
            float a = 80, sig = 80; int hasta = 0, desde = 0;
            for (int y = 0; y < H; y++)
            {
                if (y >= hasta) { a = sig; desde = y; hasta = y + 35 + azar.Next(45); sig = 80 + azar.Next(-45, 46); if (y == 0) a = 80; }
                centro[y] = a + (sig - a) * (y - desde) / (hasta - desde);
            }
            return rayo = Hacer(W, H, (x, y) =>
            {
                float d = Math.Abs(x - centro[y]);
                if (d < 5) return new Color32(255, 255, 255, 255);
                return new Color32(235, 245, 255, B(200 * (float)Math.Exp(-(d - 5) / 9f)));
            });
        }

        public static Sprite Meteoro() => meteoro ? meteoro : meteoro = Hacer(200, 260, (x, y) =>
        {
            // La roca abajo a la izquierda y la cola hacia arriba a la derecha.
            float dx = x - 60, dy = y - 60, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 40)
            {
                float g = 60 + 30 * (float)Math.Sin(x * .35f) * (float)Math.Cos(y * .3f) + (dx + dy < -20 ? 90 : 0);
                return new Color32(B(g + 50), B(g * .75f), B(g * .5f), 255);
            }
            if (d < 52) return new Color32(255, 220, 90, B(255 * (52 - d) / 12f + 60));
            float l = dx * .4f + dy * .92f, t = Math.Abs(dx * .92f - dy * .4f);
            float ancho = 50 * (1 - l / 205f);
            if (l < 0 || t > ancho || ancho <= 0) return default;
            float k = 1 - t / ancho;
            return new Color32(255, B(70 + 170 * k), B(90 * k * k), B(255 * k * (1 - l / 205f)));
        });

        /// Logo del nivel: luna roja sobre un cielo oscuro con siluetas de lápidas.
        public static Sprite Logo() => logo ? logo : logo = Hacer(256, 256, (x, y) =>
        {
            float bx = Borde(x, y, 256, 26);
            if (bx > 0) return default;
            if (bx > -8) return new Color32(70, 12, 24, 255);
            bool tumba(int cx, int w, int h) { int ax = Math.Abs(x - cx); return ax < w && y < h + (int)Math.Sqrt(Math.Max(0, w * w - ax * ax)); }
            if (y < 46 + 6 * Math.Sin(x * .05) || tumba(60, 22, 70) || tumba(128, 28, 88) || tumba(200, 20, 62)) return new Color32(14, 8, 22, 255);
            float d = (float)Math.Sqrt((x - 140) * (x - 140) + (y - 165) * (y - 165));
            if (d < 52)
            {
                bool crater = Math.Pow(x - 122, 2) + Math.Pow(y - 178, 2) < 120 || Math.Pow(x - 158, 2) + Math.Pow(y - 150, 2) < 200 || Math.Pow(x - 150, 2) + Math.Pow(y - 192, 2) < 60;
                return crater ? new Color32(176, 36, 38, 255) : new Color32(228, 62, 52, 255);
            }
            float halo = (float)Math.Exp(-(d - 52) / 38f);
            return new Color32(B(38 + 150 * halo), B(16 + 26 * halo), B(52 + 10 * halo), 255);
        });
    }
}

using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Apocalipsis
{
    /// Rayos y meteoros dibujados por el mod, y partículas del juego.
    static class Efectos
    {
        class Cosa { public GameObject G; public SpriteRenderer R; public float T, Dura; public Vector3 De, A; public Action<Vector3> Fin; public int Fila; }
        static readonly List<Cosa> cosas = new List<Cosa>();

        public static void Limpiar()
        {
            foreach (var c in cosas) if (c.G) Object.Destroy(c.G);
            cosas.Clear();
        }

        public static void Particula(ParticleType t, Vector3 pos, int fila)
        {
            var pm = ParticleManager.Instance;
            if (pm) pm.SetParticle(t, pos, fila < 0 ? 4 : fila, true, 1f);
        }

        static Cosa Nueva(string nombre, Sprite s, float dura)
        {
            var g = new GameObject(nombre);
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = s;
            foreach (var n in new[] { "zombie4", "bullet4", "particle4", "particle5" }) { int id = SortingLayer.NameToID(n); if (id != 0) r.sortingLayerID = id; }
            r.sortingOrder = 30000;
            var c = new Cosa { G = g, R = r, Dura = dura };
            cosas.Add(c);
            return c;
        }

        public static void Rayo(Vector3 pos, int fila, Color color)
        {
            var c = Nueva("Rayo", Dibujo.Rayo(), .3f);
            c.R.color = color;
            c.De = c.A = pos + new Vector3(0, 3.6f); // el dibujo mide 7,2 de alto: la punta cae en el objetivo
            c.G.transform.position = c.De;
            c.G.transform.localScale = new Vector3(UnityEngine.Random.value < .5f ? -1f : 1f, 1f, 1f);
            Particula(ParticleType.ElectricSplat, pos, fila);
            GameAPP.PlaySound(SoundType.ThunderLightning, .35f, 1f);
        }

        public static void Meteoro(Vector3 pos, int fila, Action<Vector3> alCaer)
        {
            var c = Nueva("Meteoro", Dibujo.Meteoro(), .8f);
            c.De = pos + new Vector3(4f, 9f); c.A = pos + new Vector3(0, .3f);
            c.Fila = fila; c.Fin = alCaer;
            c.G.transform.position = c.De;
        }

        public static void Tick(float dt)
        {
            for (int i = cosas.Count - 1; i >= 0; i--)
            {
                var c = cosas[i];
                c.T += dt / c.Dura;
                if (!c.G) { cosas.RemoveAt(i); continue; }
                if (c.T >= 1f)
                {
                    cosas.RemoveAt(i);
                    Object.Destroy(c.G);
                    if (c.Fin == null) continue;
                    Particula(ParticleType.BombCloud, c.A, c.Fila);
                    GameAPP.PlaySound(SoundType.CherryBomb, .6f, 1f);
                    ScreenShake.TriggerShake(.15f);
                    c.Fin(c.A);
                    continue;
                }
                c.G.transform.position = Vector3.Lerp(c.De, c.A, c.T * c.T) + (c.Fin == null ? Vector3.zero : new Vector3(.4f, .7f)); // la roca no está en el centro del dibujo
                if (c.Fin == null) { var k = c.R.color; k.a = 1f - c.T; c.R.color = k; }
            }
        }
    }
}

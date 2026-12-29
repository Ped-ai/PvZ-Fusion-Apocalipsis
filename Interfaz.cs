using System;
using System.Collections.Generic;
using System.Linq;
using Il2Cpp;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Apocalipsis
{
    /// El marcador de arriba y la pantalla para elegir mejoras.
    static class Interfaz
    {
        static Canvas lienzo;
        static GameObject marcador, eleccion;
        static TextMeshProUGUI titulo, detalle;
        static RectTransform relleno;
        static Image rellenoColor, cielo;

        class Carta { public RectTransform T; public Mejora M; }
        static readonly List<Carta> cartas = new List<Carta>();
        static RectTransform barajar;
        static int barajadas;
        static float abierta;
        static bool premio;

        static int Coste => Ajustes.CosteBarajar << Math.Min(barajadas, 8);

        static readonly Dictionary<Rareza, (Color c, string n)> Estilo = new Dictionary<Rareza, (Color, string)>
        {
            [Rareza.Comun] = (new Color(.55f, .8f, .45f), "COMUN"),
            [Rareza.Rara] = (new Color(.35f, .68f, 1f), "RARA"),
            [Rareza.Legendaria] = (new Color(1f, .76f, .2f), "LEGENDARIA"),
            [Rareza.Maldita] = (new Color(.95f, .25f, .3f), "MALDITA")
        };

        // ---------- Piezas ----------
        static RectTransform Rect(string n, Transform padre, float x, float y, float w, float h)
        {
            var g = new GameObject(n);
            var r = g.AddComponent<RectTransform>();
            r.SetParent(padre, false);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }
        static Image Imagen(string n, Transform padre, float x, float y, float w, float h, Sprite s, Color c, bool trozos = true)
        {
            var i = Rect(n, padre, x, y, w, h).gameObject.AddComponent<Image>();
            i.sprite = s; i.color = c; i.raycastTarget = false;
            if (trozos && s) i.type = Image.Type.Sliced;
            return i;
        }
        static TextMeshProUGUI Texto(Transform padre, float x, float y, float w, float h, string s, float tam, Color c)
        {
            var t = Rect("Texto", padre, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            if (GameAPP.font) t.font = GameAPP.font;
            t.text = s; t.fontSize = tam; t.color = c; t.raycastTarget = false;
            t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = true;
            return t;
        }

        static void Crear()
        {
            if (lienzo) return;
            var g = new GameObject("ApocalipsisUI");
            Object.DontDestroyOnLoad(g);
            lienzo = g.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 500;
            var e = g.AddComponent<CanvasScaler>();
            e.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            e.referenceResolution = new Vector2(1920, 1080);
            e.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // cabe en cualquier ventana

            var raiz = Rect("Marcador", g.transform, 0, 0, 0, 0);
            raiz.anchorMin = Vector2.zero; raiz.anchorMax = Vector2.one; raiz.offsetMin = raiz.offsetMax = Vector2.zero;
            marcador = raiz.gameObject;
            cielo = Imagen("Cielo", raiz, 0, 0, 0, 0, null, new Color(0, 0, 0, 0), false);
            cielo.rectTransform.anchorMin = Vector2.zero; cielo.rectTransform.anchorMax = Vector2.one;

            var caja = Imagen("Caja", raiz, 0, 12, 640, 74, Dibujo.Panel(), new Color(.07f, .04f, .11f, .82f)).rectTransform;
            caja.anchorMin = caja.anchorMax = caja.pivot = new Vector2(.5f, 0f);
            titulo = Texto(caja, -165, 14, 300, 40, "", 28, Color.white);
            detalle = Texto(caja, 150, 14, 330, 40, "", 22, new Color(.85f, .8f, .95f));
            Imagen("Fondo", caja, 0, -18, 600, 16, Dibujo.Panel(), new Color(0, 0, 0, .7f)).pixelsPerUnitMultiplier = 4f;
            rellenoColor = Imagen("Relleno", caja, -300, -18, 600, 16, Dibujo.Panel(), Color.red);
            rellenoColor.pixelsPerUnitMultiplier = 4f;
            relleno = rellenoColor.rectTransform;
            relleno.pivot = new Vector2(0, .5f);
        }

        static string Reloj(float s) => ((int)Math.Ceiling(Math.Max(0, s))) + " s";

        public static void Marcador(bool ver)
        {
            if (!ver) { if (marcador && marcador.activeSelf) marcador.SetActive(false); return; }
            Crear();
            if (!marcador.activeSelf) marcador.SetActive(true);
            // La barra y los botones de oleadas del juego no sirven en este modo.
            var ui = InGameUI.Instance;
            if (ui)
            {
                if (ui.LevProgress && ui.LevProgress.activeSelf) ui.LevProgress.SetActive(false);
                if (ui.nextWaveButton && ui.nextWaveButton.gameObject.activeSelf) ui.nextWaveButton.gameObject.SetActive(false);
                if (ui.autoNextWaveButton && ui.autoNextWaveButton.gameObject.activeSelf) ui.autoNextWaveButton.gameObject.SetActive(false);
            }
            float avance; Color color;
            if (Modo.Fase != Fase.Oleada)
            {
                Poner(titulo, "Oleada " + (Modo.Oleada + 1) + " en " + Reloj(Modo.Reloj));
                Poner(detalle, "Record: " + Modo.Record);
                avance = Mathf.Clamp01(Modo.Reloj / (Modo.Fase == Fase.Preparar ? Ajustes.PrimeraOleada : Ajustes.Descanso));
                color = new Color(.45f, .55f, .95f);
            }
            else if (Oleadas.Jefe != null && Oleadas.Jefe)
            {
                Poner(titulo, Oleadas.JefeNombre);
                Poner(detalle, Math.Max(0, Oleadas.Jefe.theHealth) + " / " + Oleadas.JefeVida);
                avance = Mathf.Clamp01(Oleadas.Jefe.theHealth / (float)Oleadas.JefeVida);
                color = new Color(.95f, .2f, .25f);
            }
            else
            {
                Poner(titulo, "Oleada " + Modo.Oleada);
                Poner(detalle, "Quedan " + Oleadas.Quedan + "   Record: " + Modo.Record);
                avance = Oleadas.Avance;
                color = new Color(1f, .6f, .2f);
            }
            relleno.sizeDelta = new Vector2(Math.Max(16f, 600f * avance), 16f);
            rellenoColor.color = color;
            // El cielo se tiñe según el evento.
            var meta = Modo.Fase != Fase.Oleada ? new Color(0, 0, 0, 0) : Oleadas.Evento switch
            {
                Evento.LunaDeSangre => new Color(.7f, 0, .05f, .2f),
                Evento.Tumbas => new Color(.1f, .45f, .2f, .13f),
                Evento.Jefe => new Color(.3f, 0, .4f, .16f),
                _ => new Color(0, 0, 0, 0)
            };
            cielo.color = Color.Lerp(cielo.color, meta, Time.unscaledDeltaTime * 2f);
        }
        static void Poner(TextMeshProUGUI t, string s) { if (t.text != s) t.text = s; }

        // ---------- Elegir mejora ----------
        public static void Abrir(List<Mejora> opciones, bool nueva = true)
        {
            Crear();
            Marcador(false);
            if (eleccion) Object.Destroy(eleccion);
            cartas.Clear();
            abierta = Time.unscaledTime;
            if (nueva) { barajadas = 0; premio = Modo.Oleada % Ajustes.CadaJefe == 0; }

            var raiz = Rect("Eleccion", lienzo.transform, 0, 0, 0, 0);
            raiz.anchorMin = Vector2.zero; raiz.anchorMax = Vector2.one; raiz.offsetMin = raiz.offsetMax = Vector2.zero;
            eleccion = raiz.gameObject;
            var sombra = Imagen("Sombra", raiz, 0, 0, 0, 0, null, new Color(.03f, .01f, .06f, .8f), false);
            sombra.rectTransform.anchorMin = Vector2.zero; sombra.rectTransform.anchorMax = Vector2.one;

            Texto(raiz, 0, 440, 1500, 70, "Oleada " + Modo.Oleada + " superada", 54, Color.white);
            Texto(raiz, 0, 382, 1500, 44, "Elige una mejora (clic o teclas 1, 2 y 3)", 28, new Color(.8f, .75f, .9f));

            for (int i = 0; i < opciones.Count; i++) CrearCarta(raiz, opciones[i], (i - (opciones.Count - 1) / 2f) * 460f, i + 1);

            barajar = Imagen("Barajar", raiz, 0, -290, 420, 66, Dibujo.Panel(), new Color(.25f, .2f, .4f)).rectTransform;
            bool llega = Board.Instance.theSun >= Coste;
            Texto(barajar, 0, 0, 410, 60, "Barajar (R): " + Coste + " soles", 28, llega ? Color.white : new Color(.6f, .55f, .65f));

            // Lo que ya llevas.
            var tengo = Mejoras.Tomadas;
            if (tengo.Count == 0) return;
            float paso = Math.Min(92f, 1700f / tengo.Count);
            for (int i = 0; i < tengo.Count; i++)
            {
                float x = (i - (tengo.Count - 1) / 2f) * paso;
                Imagen("Hueco", raiz, x, -420, 78, 78, Dibujo.Panel(), new Color(.12f, .09f, .18f));
                Imagen("Borde", raiz, x, -420, 78, 78, Dibujo.Marco(), Estilo[tengo[i].R].c);
                Icono(raiz, tengo[i].Icono, x, -414, 54);
                Texto(raiz, x + 24, -446, 60, 30, "x" + tengo[i].N, 22, Color.white);
            }
        }

        static void Icono(Transform padre, PlantType t, float x, float y, float tam)
        {
            if (!GameAPP.resourcesManager.plantPreviews.TryGetValue(t, out var v) || !v) return;
            var r = v.GetComponent<SpriteRenderer>();
            if (!r || !r.sprite) return;
            Imagen("Icono", padre, x, y, tam, tam, r.sprite, Color.white, false).preserveAspect = true;
        }

        static void CrearCarta(Transform raiz, Mejora m, float x, int n)
        {
            var (color, rareza) = Estilo[m.R];
            var c = Rect("Carta" + n, raiz, x, 40, 410, 540);
            Imagen("Fondo", c, 0, 0, 410, 540, Dibujo.Panel(), Color.Lerp(new Color(.1f, .08f, .15f), color, .12f));
            Imagen("Borde", c, 0, 0, 410, 540, Dibujo.Marco(), color);
            Texto(c, 0, 232, 380, 36, rareza, 24, color);
            Imagen("Hueco", c, 0, 105, 210, 190, Dibujo.Panel(), new Color(0, 0, 0, .35f));
            Icono(c, m.Icono, 0, 105, 165);
            Texto(c, 0, -30, 380, 50, m.Nombre, 34, Color.white);
            Texto(c, 0, -125, 375, 130, m.Que(m.N + 1), 25, new Color(.88f, .86f, .93f));
            Texto(c, 0, -228, 380, 34, m.Max >= 99 ? "[" + n + "]" : "[" + n + "]   Nivel " + (m.N + 1) + " de " + m.Max, 22, new Color(.65f, .6f, .75f));
            cartas.Add(new Carta { T = c, M = m });
        }

        static bool Encima(RectTransform r)
        {
            Vector3 p = r.position, e = r.lossyScale, m = Input.mousePosition;
            var t = r.sizeDelta;
            return Math.Abs(m.x - p.x) < t.x * e.x / 2 && Math.Abs(m.y - p.y) < t.y * e.y / 2;
        }

        public static void TickEleccion(Board b)
        {
            if (!eleccion) return;
            float t = Time.unscaledTime - abierta;
            bool listo = t > .5f, clic = listo && Input.GetMouseButtonDown(0); // evita elegir sin querer al ir a plantar
            for (int i = 0; i < cartas.Count; i++)
            {
                var c = cartas[i];
                float entra = Mathf.Clamp01((t - i * .08f) / .25f), meta = (Encima(c.T) ? 1.06f : 1f) * (.6f + .4f * entra);
                c.T.localScale = Vector3.one * Mathf.Lerp(c.T.localScale.x, meta, Time.unscaledDeltaTime * 14f);
                if ((clic && Encima(c.T)) || (listo && Input.GetKeyDown(KeyCode.Alpha1 + i))) { Tomar(i); return; }
            }
            if ((clic && Encima(barajar)) || (listo && Input.GetKeyDown(KeyCode.R)))
            {
                if (b.theSun < Coste) { GameAPP.PlaySound(SoundType.Buzzer, .5f, 1f); return; }
                b.UseSun(Coste);
                barajadas++;
                GameAPP.PlaySound(SoundType.Tap, .5f, 1f);
                Abrir(Mejoras.Sortear(3, premio), false);
            }
        }

        public static void Tomar(int i)
        {
            GameAPP.PlaySound(SoundType.Fertilizer, .6f, 1f);
            Modo.Elegida(cartas[i].M);
        }

        public static void Cerrar()
        {
            if (eleccion) Object.Destroy(eleccion);
            eleccion = null;
            cartas.Clear();
            if (marcador) marcador.SetActive(false);
        }
    }
}

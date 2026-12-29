using System;
using System.Collections.Generic;
using System.Linq;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace Apocalipsis
{
    enum Rareza { Comun, Rara, Legendaria, Maldita }

    class Mejora
    {
        public string Nombre; public Rareza R; public int Max; public PlantType Icono;
        public Func<int, string> Que;      // descripción según el nivel que se obtendría
        public Action<Board> AlTomar;      // efecto inmediato
        public int N;                      // nivel actual
    }

    static class Mejoras
    {
        public static readonly List<Mejora> Todas = new List<Mejora>();
        static readonly System.Random Azar = new System.Random();

        static Mejora M(Rareza r, string nombre, int max, PlantType icono, Func<int, string> que, Action<Board> alTomar = null)
        {
            var m = new Mejora { R = r, Nombre = nombre, Max = max, Icono = icono, Que = que, AlTomar = alTomar };
            Todas.Add(m);
            return m;
        }

        // ---------- Comunes ----------
        static readonly Mejora Abono = M(Rareza.Comun, "Abono feroz", 8, PlantType.Peashooter, n => "Tus plantas hacen\n+25% de ataque");
        static readonly Mejora Savia = M(Rareza.Comun, "Savia veloz", 6, PlantType.ThreePeater, n => "Tus plantas atacan\n15% mas rapido");
        static readonly Mejora Corteza = M(Rareza.Comun, "Corteza dura", 6, PlantType.WallNut, n => "Tus plantas tienen\n+30% de vida");
        static readonly Mejora Rocio = M(Rareza.Comun, "Rocio nocturno", 5, PlantType.WaterAloes, n => $"Cada 4 s tus plantas\nse curan un {3 * n}%");
        static readonly Mejora Almas = M(Rareza.Comun, "Cosecha de almas", 6, PlantType.SunFlower, n => $"Cada zombi caido\nte da {5 * n} soles");
        static readonly Mejora Luna = M(Rareza.Comun, "Luna generosa", 6, PlantType.Plantern, n => $"+{100 * n} soles al empezar\ncada oleada");
        static readonly Mejora Semillas = M(Rareza.Comun, "Semillas rapidas", 5, PlantType.Marigold, n => $"Las cartas recargan\n{25 * n}% mas rapido");
        static readonly Mejora Bolsa = M(Rareza.Comun, "Bolsa de soles", 99, PlantType.SunFlower, n => "Recibes 600 soles\nahora mismo", b => b.GetSun(600));
        // ---------- Raras ----------
        static readonly Mejora Tormenta = M(Rareza.Rara, "Tormenta", 6, PlantType.ElectricOnion, n => $"Cada 6 s caen {1 + n} rayos\nde {Golpe(150)} de ataque");
        static readonly Mejora Escarcha = M(Rareza.Rara, "Escarcha", 4, PlantType.IceShroom, n => $"Cada 14 s congelas {.5f + .5f * n:0.#} s a\ntodos y quedan lentos");
        static readonly Mejora Cadaver = M(Rareza.Rara, "Cadaver explosivo", 5, PlantType.CherryBomb, n => $"Al caer, los zombis explotan:\n{Golpe(60 * n)} a los de cerca");
        static readonly Mejora Espinas = M(Rareza.Rara, "Zarzas", 5, PlantType.Caltrop, n => $"Los zombis junto a tus plantas\npierden {Golpe(30 * n)} por segundo");
        static readonly Mejora Refuerzos = M(Rareza.Rara, "Refuerzos", 99, PlantType.Pot, n => "Aparecen 3 fusiones\nal azar en tu jardin", LlamarRefuerzos);
        static readonly Mejora Podadoras = M(Rareza.Rara, "Podadoras nuevas", 99, PlantType.Magnetshroom, n => "Recuperas todas\nlas podadoras", PonerPodadoras);
        static readonly Mejora Coraza = M(Rareza.Rara, "Coraza lunar", 5, PlantType.Pumpkin, n => $"Cada oleada tus plantas\nganan {250 * n} de escudo");
        static readonly Mejora Verdugo = M(Rareza.Rara, "Guadana", 3, PlantType.Swordshroom, n => $"Los zombis con menos del\n{8 * n}% de vida caen al instante");
        // ---------- Legendarias ----------
        static readonly Mejora Meteoros = M(Rareza.Legendaria, "Lluvia de meteoros", 4, PlantType.DoomShroom, n => $"Cada 12 s caen {n} meteoros\nde {Golpe(900)} sobre los mas fuertes");
        static readonly Mejora Traicion = M(Rareza.Legendaria, "Traicion", 4, PlantType.HypnoShroom, n => $"En cada oleada, {2 * n} zombis\nse pasan a tu bando");
        static readonly Mejora Umbral = M(Rareza.Legendaria, "Guardian del umbral", 3, PlantType.Jalapeno, n => (n == 1 ? "Una vez" : n + " veces") + " por oleada, quien llegue\na tu casa arde con toda su fila");
        // ---------- Malditas ----------
        static readonly Mejora Pacto = M(Rareza.Maldita, "Pacto de sangre", 3, PlantType.Chomper, n => "+80% de ataque, pero los\nzombis tienen +30% de vida");
        static readonly Mejora Avaricia = M(Rareza.Maldita, "Avaricia", 3, PlantType.Marigold, n => "+15 soles por zombi, pero\nvienen un 25% mas");
        static readonly Mejora Cristal = M(Rareza.Maldita, "Plantas de cristal", 2, PlantType.IceLotus, n => "Atacan 50% mas rapido, pero\npierden 30% de vida");

        // ---------- Totales ----------
        static float Ataque => .25f * Abono.N + .8f * Pacto.N;
        static float Velocidad => .15f * Savia.N + .5f * Cristal.N;
        static float Vida => .3f * Corteza.N - .3f * Cristal.N;
        public static float VidaZombis => 1f + .3f * Pacto.N;
        public static float MasZombis => 1f + .25f * Avaricia.N;
        // El daño de las mejoras crece con las oleadas para que no se queden cortas.
        static int Golpe(int d) => (int)(d * (1f + .1f * Math.Max(0, Modo.Oleada - 1)));

        static readonly Dictionary<int, int> puestas = new Dictionary<int, int>(); // planta -> versión aplicada
        static int version, umbralUsado;
        static float tRocio, tTormenta, tEscarcha, tZarzas, tMeteoros, tTraicion;
        static int traidores;

        public static void Reiniciar()
        {
            foreach (var m in Todas) m.N = 0;
            puestas.Clear(); version = 0; umbralUsado = 0; traidores = 0;
            tRocio = tTormenta = tEscarcha = tZarzas = tMeteoros = tTraicion = 0;
        }

        public static List<Mejora> Tomadas => Todas.Where(m => m.N > 0).ToList();

        public static List<Mejora> Sortear(int cuantas, bool premioDeJefe)
        {
            var libres = Todas.Where(m => m.N < m.Max && (m.R != Rareza.Maldita || Modo.Oleada >= 3)).ToList();
            var r = new List<Mejora>();
            if (premioDeJefe)
            {
                var l = libres.Where(m => m.R == Rareza.Legendaria).ToList();
                if (l.Count > 0) { var m = l[Azar.Next(l.Count)]; r.Add(m); libres.Remove(m); }
            }
            while (r.Count < cuantas && libres.Count > 0)
            {
                double suma = libres.Sum(Peso), x = Azar.NextDouble() * suma;
                var m = libres[libres.Count - 1];
                foreach (var c in libres) if ((x -= Peso(c)) <= 0) { m = c; break; }
                r.Add(m); libres.Remove(m);
            }
            return r;
        }
        static double Peso(Mejora m) => m.R switch
        {
            Rareza.Comun => 10, Rareza.Rara => 5 + Math.Min(3, Modo.Oleada * .15), Rareza.Legendaria => 2 + Math.Min(3, Modo.Oleada * .12), _ => 3
        };

        public static void Aplicar(Board b, Mejora m)
        {
            m.N++; version++;
            MelonLogger.Msg($"Mejora: {m.Nombre} (nivel {m.N})");
            m.AlTomar?.Invoke(b);
        }

        public static void AlEmpezarOleada(Board b)
        {
            umbralUsado = 0;
            traidores = 2 * Traicion.N; tTraicion = 4f;
            if (Luna.N > 0) b.GetSun(100 * Luna.N);
            if (Coraza.N > 0) foreach (var p in Plantas()) p.GetShield(250 * Coraza.N);
        }

        public static void AlMorir(Board b, Vector3 pos)
        {
            int soles = 5 * Almas.N + 15 * Avaricia.N;
            if (soles > 0) b.GetSun(soles);
            if (Cadaver.N == 0) return;
            Efectos.Particula(ParticleType.BombCloudSmall, pos, -1);
            foreach (var z in Oleadas.Vivos.Where(z => Dist(z.transform.position, pos) < 1.6f).ToList()) Dano(z, Golpe(60 * Cadaver.N));
        }

        public static List<Plant> Plantas()
        {
            var l = new List<Plant>();
            foreach (var p in Lawnf.GetAllPlants()) if (p && !p.dying && p.thePlantHealth > 0) l.Add(p);
            return l;
        }
        static float Dist(Vector2 a, Vector2 b) => (a - b).magnitude;
        static List<Plant> plantas = new List<Plant>();

        static void Dano(Zombie z, int d)
        {
            var de = plantas.FirstOrDefault(p => p);
            if (!z || !de) return;
            z.TakeDamage(d, de.Cast<IDamageMaker>(), DamageType.Normal, PlantType.Nothing, false);
        }

        static bool Toca(ref float t, float dt, float cada) { if ((t += dt) < cada) return false; t = 0; return true; }

        public static void Tick(Board b, float dt)
        {
            plantas = Plantas();
            foreach (var p in plantas) Potenciar(p);

            if (Rocio.N > 0 && Toca(ref tRocio, dt, 4f))
                foreach (var p in plantas) if (p.thePlantHealth < p.thePlantMaxHealth) p.Recover(p.thePlantMaxHealth * .03f * Rocio.N);
            if (Semillas.N > 0 && InGameUI.Instance)
                foreach (var c in InGameUI.Instance.cards) if (c && !c.isAvailable && c.CD < c.fullCD) c.CD += dt * .25f * Semillas.N;

            var vivos = Oleadas.Vivos.Where(z => z.transform.position.x < 10f).ToList();
            if (vivos.Count == 0) return;

            if (Tormenta.N > 0 && Toca(ref tTormenta, dt, 6f))
                foreach (var z in vivos.OrderBy(_ => Azar.Next()).Take(1 + Tormenta.N).ToList())
                {
                    Efectos.Rayo(z.transform.position + new Vector3(0, .5f), z.theZombieRow, new Color(.6f, .85f, 1f));
                    Dano(z, Golpe(150));
                }
            if (Escarcha.N > 0 && Toca(ref tEscarcha, dt, 14f))
            {
                foreach (var z in vivos) if (z) { z.SetFreeze(.5f + .5f * Escarcha.N); z.SetCold(5f); }
                GameAPP.PlaySound(SoundType.Frozen, .5f, 1f);
            }
            if (Espinas.N > 0 && Toca(ref tZarzas, dt, 1f))
                foreach (var z in vivos)
                    if (z && plantas.Any(p => p && p.thePlantRow == z.theZombieRow && Math.Abs(p.transform.position.x - z.transform.position.x) < 1.2f)) Dano(z, Golpe(30 * Espinas.N));
            if (Meteoros.N > 0 && Toca(ref tMeteoros, dt, 12f))
                foreach (var z in vivos.Where(z => z).OrderByDescending(z => z.theHealth).Take(Meteoros.N).ToList())
                    Efectos.Meteoro(z.transform.position, z.theZombieRow, donde =>
                    {
                        foreach (var q in Oleadas.Vivos.Where(q => Dist(q.transform.position, donde) < 1.9f).ToList()) Dano(q, Golpe(900));
                    });
            if (Verdugo.N > 0)
                foreach (var z in vivos)
                    if (z && !Oleadas.EsJefe(z) && z.theHealth > 0 && z.theHealth < z.theMaxHealth * .08f * Verdugo.N) Dano(z, (int)Math.Min(int.MaxValue / 4, z.CurrentAllHealth + 100));
            if (traidores > 0 && Toca(ref tTraicion, dt, 5f))
            {
                var z = vivos.Where(q => q && !Oleadas.EsJefe(q) && q.theZombieType < ZombieType.UltimateGargantuar).OrderBy(_ => Azar.Next()).FirstOrDefault();
                if (z) { traidores--; Efectos.Particula(ParticleType.MindControl, z.transform.position, z.theZombieRow); z.SetMindControl(); }
            }
            if (umbralUsado < Umbral.N)
            {
                float limite = Mouse.Instance.GetBoxXFromColumn(0) - 1f;
                var z = vivos.FirstOrDefault(q => q && q.theHealth > 0 && q.transform.position.x < limite && !HayPodadora(b, q.theZombieRow));
                if (z)
                {
                    umbralUsado++;
                    MelonLogger.Msg($"Guardian del umbral: fila {z.theZombieRow + 1} ({umbralUsado} de {Umbral.N})");
                    int fila = z.theZombieRow;
                    for (int c = 0; c < b.columnNum; c++) Efectos.Particula(ParticleType.Fire, new Vector3(Mouse.Instance.GetBoxXFromColumn(c), Mouse.Instance.GetBoxYFromRow(fila) + .3f), fila);
                    GameAPP.PlaySound(SoundType.Jalapeno, .7f, 1f);
                    foreach (var q in vivos.Where(q => q && q.theZombieRow == fila).ToList())
                        if (Oleadas.EsJefe(q)) { Dano(q, Golpe(1800)); q.KnockBack(4f); }
                        else Dano(q, (int)Math.Min(int.MaxValue / 4, q.CurrentAllHealth + 100));
                    Modo.Texto("El guardian protege tu casa!", 3f);
                }
            }
        }

        // Los multiplicadores del propio juego: así también cuentan para las balas y las fusiones.
        static void Potenciar(Plant p)
        {
            int id = p.GetInstanceID();
            if (version == 0 || (puestas.TryGetValue(id, out int v) && v == version)) return;
            puestas[id] = version;
            p.ModifyDamage(PlantDamageAdder.Shooting, Ataque, false, new Il2CppSystem.Nullable<float>(1000f)); // el máximo no puede ir vacío
            p.ModifySpeed(PlantSpeedAdder.Shooting, Velocidad);
            p.ModifyHealth(PlantHealthAdder.Shooting, Vida, false);
        }

        static bool HayPodadora(Board b, int fila)
        {
            foreach (var m in b.mowerArray) if (m && m.theMowerRow == fila) return true;
            return false;
        }

        static void PonerPodadoras(Board b)
        {
            for (int f = 0; f < b.rowNum; f++)
                if (!HayPodadora(b, f)) CreateMower.Instance.SetMower(MowerType.LawnMower, GameAPP.mower_x, f);
        }

        static readonly PlantType[] Basicas =
        {
            PlantType.Peashooter, PlantType.SunFlower, PlantType.WallNut, PlantType.Chomper, PlantType.FumeShroom, PlantType.ThreePeater, PlantType.Cactus,
            PlantType.StarFruit, PlantType.Magnetshroom, PlantType.Cabbagepult, PlantType.Cornpult, PlantType.Melonpult, PlantType.Garlic, PlantType.TorchWood
        };

        static void LlamarRefuerzos(Board b)
        {
            var ocupadas = new HashSet<(int, int)>(Plantas().Select(p => (p.thePlantColumn, p.thePlantRow)));
            var sitios = new List<(int c, int f)>();
            for (int c = 0; c < 7; c++) for (int f = 0; f < b.rowNum; f++) if (!ocupadas.Contains((c, f))) sitios.Add((c, f));
            int puestos = 0;
            foreach (var s in sitios.OrderBy(_ => Azar.Next()))
            {
                if (puestos >= 3) break;
                var t = PlantType.Peashooter;
                for (int i = 0; i < 40; i++)
                    if (MixData.TryGetMix(Basicas[Azar.Next(Basicas.Length)], Basicas[Azar.Next(Basicas.Length)], out var c) && GameAPP.resourcesManager.plantPrefabs.ContainsKey(c)) { t = c; break; }
                if (CreatePlant.Instance.SetPlant(s.c, s.f, t, null, default, true, true)) puestos++;
            }
            if (puestos < 3) { b.GetSun(200 * (3 - puestos)); Modo.Texto("No caben todos: recibes soles a cambio"); }
        }
    }
}

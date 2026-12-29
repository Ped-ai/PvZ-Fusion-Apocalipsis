using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace Apocalipsis
{
    enum Evento { Ninguno, LunaDeSangre, Estampida, Gigantes, Tumbas, Jefe }

    /// Qué zombis salen en cada oleada, los eventos especiales y los jefes.
    static class Oleadas
    {
        // (zombi, puntos que cuesta, oleada desde la que aparece)
        static readonly (ZombieType z, int coste, int desde)[] Tabla =
        {
            (ZombieType.NormalZombie, 1, 1), (ZombieType.ConeZombie, 2, 1), (ZombieType.PolevaulterZombie, 2, 2), (ZombieType.PaperZombie, 2, 2),
            (ZombieType.BucketZombie, 4, 3), (ZombieType.DoorZombie, 4, 3), (ZombieType.PeaShooterZombie, 3, 4), (ZombieType.WallNutZombie, 4, 4),
            (ZombieType.JackboxZombie, 5, 6), (ZombieType.FootballZombie, 7, 6), (ZombieType.PogoZombie, 5, 7), (ZombieType.LadderZombie, 5, 7),
            (ZombieType.CherryShooterZombie, 6, 8), (ZombieType.BucketNutZombie, 7, 8), (ZombieType.IronPeaZombie, 7, 9), (ZombieType.SquashZombie, 6, 9),
            (ZombieType.JalapenoZombie, 6, 11), (ZombieType.Gargantuar, 18, 11), (ZombieType.ElitePaperZombie, 14, 13), (ZombieType.BlackFootball, 20, 13),
            (ZombieType.TallNutFootballZombie, 18, 14), (ZombieType.CherryPaperZombie, 16, 16), (ZombieType.SuperPogoZombie, 16, 17), (ZombieType.GatlingFootballZombie, 20, 18),
            (ZombieType.RedGargantuar, 30, 19), (ZombieType.IronGargantuar, 38, 22), (ZombieType.UltimatePaperZombie, 55, 27), (ZombieType.UltimateFootballZombie, 60, 30), (ZombieType.UltimateGargantuar, 90, 34)
        };
        static readonly (ZombieType z, string nombre, string poder)[] Jefes =
        {
            (ZombieType.Gargantuar, "El Coloso", "llama a mas zombis"),
            (ZombieType.RedGargantuar, "El Carnicero", "enfurece y cura a los suyos"),
            (ZombieType.IronGargantuar, "El Verdugo", "lanza rayos a tus plantas"),
            (ZombieType.SuperGargantuar, "La Noche Eterna", "tiene todos los poderes")
        };

        static readonly System.Random Azar = new System.Random();
        static readonly Queue<ZombieType> cola = new Queue<ZombieType>();
        static readonly Dictionary<int, (Zombie z, Vector3 pos)> vivos = new Dictionary<int, (Zombie, Vector3)>();
        static float siguiente, intervalo, sobra, poder;
        static int ultimaFila = -1, total, nJefe;

        public static Evento Evento { get; private set; }
        public static Zombie Jefe { get; private set; }
        public static int JefeVida { get; private set; }
        public static string JefeNombre => Jefes[nJefe].nombre;
        public static int Quedan => cola.Count + vivos.Count;
        public static float Avance => total == 0 ? 0 : Mathf.Clamp01(1f - Quedan / (float)Math.Max(total, Quedan));
        public static bool Terminada => cola.Count == 0 && Jefe == null && (vivos.Count == 0 || sobra > Ajustes.LimiteOleada);
        public static IEnumerable<Zombie> Vivos => vivos.Values.Where(v => Vale(v.z)).Select(v => v.z);

        static bool Vale(Zombie z) => z && !z.isMindControlled && z.theHealth > 0;
        public static bool EsJefe(Zombie z) => Jefe != null && z && Jefe && z.Pointer == Jefe.Pointer;

        public static void Reiniciar()
        {
            cola.Clear(); vivos.Clear(); Jefe = null; Evento = Evento.Ninguno; total = 0; ultimaFila = -1;
        }

        public static void Preparar(Board b, int o)
        {
            Evento = o % Ajustes.CadaJefe == 0 ? Evento.Jefe : o % Ajustes.CadaEvento == 0 ? (Evento)(1 + Azar.Next(4)) : Evento.Ninguno;
            float puntos = Ajustes.Puntos(o) * Mejoras.MasZombis;
            float vida = Ajustes.Vida(o) * Mejoras.VidaZombis, vel = 1f;
            var tabla = Tabla.Where(t => t.desde <= o && GameAPP.resourcesManager.zombiePrefabs.ContainsKey(t.z)).ToList();
            string aviso = "Oleada " + o;
            switch (Evento)
            {
                case Evento.LunaDeSangre: vel = 1.4f; aviso += ": LUNA DE SANGRE\nLos zombis corren mas"; break;
                case Evento.Estampida: puntos *= 1.3f; tabla = tabla.Where(t => t.coste <= 4).ToList(); aviso += ": ESTAMPIDA\nMuchisimos zombis debiles"; break;
                case Evento.Gigantes: puntos *= .75f; vida *= 1.5f; aviso += ": GIGANTES\nMas grandes y resistentes"; break;
                case Evento.Tumbas: puntos *= .85f; aviso += ": TUMBAS ABIERTAS\nSalen en mitad del jardin"; break;
                case Evento.Jefe: puntos *= .6f; break;
            }
            b.config.zombieHealthMultiplier = vida;
            b.config.zombieSpeedMultiplier = vel;

            cola.Clear();
            var lista = new List<ZombieType>();
            // Con muchos puntos se descartan los zombis más baratos para no pasar del máximo.
            float media = puntos / Ajustes.MaxZombis;
            if (Evento != Evento.Estampida)
            {
                var caros = tabla.Where(t => t.coste >= media).ToList();
                if (caros.Count >= 3) tabla = caros;
            }
            while (puntos >= 1 && lista.Count < Ajustes.MaxZombis)
            {
                var sirven = tabla.Where(t => t.coste <= puntos).ToList();
                if (sirven.Count == 0) break;
                var t = sirven[Azar.Next(sirven.Count)];
                lista.Add(t.z); puntos -= t.coste;
            }
            if (lista.Count == 0) lista.Add(ZombieType.NormalZombie);
            foreach (var z in lista.OrderBy(_ => Azar.Next())) cola.Enqueue(z);
            total = cola.Count;
            intervalo = Mathf.Clamp(30f / total, .3f, 3f);
            siguiente = 1f; sobra = 0;

            if (Evento == Evento.Jefe) aviso = SacarJefe(b, o);
            Modo.Texto(aviso, 5f);
            GameAPP.PlaySound(Evento == Evento.Jefe ? SoundType.FinalWave : Evento != Evento.Ninguno ? SoundType.HugeWave : SoundType.Siren, .5f, 1f);
            MelonLogger.Msg($"Oleada {o}: {total} zombis, vida x{vida:0.00}, evento {Evento}");
        }

        public static void Tick(Board b, float dt)
        {
            if (cola.Count == 0) sobra += dt;
            else if ((siguiente -= dt) <= 0)
            {
                siguiente = intervalo * (.6f + .8f * (float)Azar.NextDouble());
                Sacar(b, cola.Dequeue());
            }
            if (Jefe != null) TickJefe(b, dt);
        }

        static int Fila(Board b)
        {
            int f = Azar.Next(b.rowNum);
            if (f == ultimaFila) f = Azar.Next(b.rowNum);
            return ultimaFila = f;
        }

        static Zombie Sacar(Board b, ZombieType t, float x = 9.9f)
        {
            int fila = Fila(b);
            if (Evento == Evento.Tumbas && x > 9f) x = Mouse.Instance.GetBoxXFromColumn(5 + Azar.Next(4));
            var z = CreateZombie.Instance.SetZombie(fila, t, x);
            if (!z) return null;
            if (Evento == Evento.Gigantes) z.transform.localScale *= 1.25f;
            if (Evento == Evento.Tumbas) Efectos.Particula(ParticleType.Dirt, z.transform.position, fila);
            Apuntar(z);
            return z;
        }

        static void Apuntar(Zombie z) => vivos[z.GetInstanceID()] = (z, z.transform.position);

        /// Repasa quién sigue vivo; los que faltan desde el cuadro anterior han caído.
        public static void Contar(Board b)
        {
            foreach (var z in b.zombieArray) if (Vale(z)) Apuntar(z);
            foreach (var kv in vivos.ToList())
            {
                if (Vale(kv.Value.z)) continue;
                vivos.Remove(kv.Key);
                Modo.Bajas++;
                Mejoras.AlMorir(b, kv.Value.pos);
            }
        }

        // ---------- Jefes ----------
        static string SacarJefe(Board b, int o)
        {
            int n = o / Ajustes.CadaJefe;
            nJefe = Math.Min(n, Jefes.Length) - 1;
            Jefe = CreateZombie.Instance.SetZombie(b.rowNum / 2, Jefes[nJefe].z, 9.9f);
            if (!Jefe) { Jefe = null; MelonLogger.Error("No se pudo crear al jefe"); return "Oleada " + o; }
            JefeVida = Ajustes.VidaJefe(o);
            Jefe.theMaxHealth = JefeVida; Jefe.theHealth = JefeVida;
            Jefe.UpdateHealthText();
            Jefe.transform.localScale *= 1.35f;
            Apuntar(Jefe);
            poder = 8f;
            return $"Oleada {o}: {Jefes[nJefe].nombre}\nCuidado: {Jefes[nJefe].poder}";
        }

        static void TickJefe(Board b, float dt)
        {
            if (!Jefe || Jefe.theHealth <= 0)
            {
                Jefe = null;
                b.GetSun(500);
                Modo.Texto(JefeNombre + " ha caido! +500 soles");
                return;
            }
            bool furia = Jefe.theHealth < JefeVida / 2;
            if ((poder -= dt * (furia ? 1.5f : 1f)) > 0) return;
            poder = 11f;
            switch (nJefe == 3 ? Azar.Next(3) : nJefe)
            {
                case 0:
                    float x = Mathf.Clamp(Jefe.transform.position.x + .5f, 3f, 9.9f);
                    var tipos = Tabla.Where(t => t.desde <= Modo.Oleada && t.coste <= 7).ToList();
                    for (int i = 0; i < 3; i++) Sacar(b, tipos[Azar.Next(tipos.Count)].z, x);
                    GameAPP.PlaySound(SoundType.GargantuarThump, .6f, 1f);
                    ScreenShake.TriggerShake(.2f);
                    break;
                case 1:
                    foreach (var z in Vivos.ToList())
                    {
                        z.theHealth = Math.Min(z.theMaxHealth, z.theHealth + z.theMaxHealth / (EsJefe(z) ? 50 : 3));
                        z.UpdateHealthText();
                        Efectos.Particula(ParticleType.Health, z.transform.position, z.theZombieRow);
                    }
                    GameAPP.PlaySound(SoundType.NewspaperRargh, .7f, .8f);
                    break;
                default:
                    foreach (var p in Mejoras.Plantas().OrderBy(_ => Azar.Next()).Take(3))
                    {
                        Efectos.Rayo(p.transform.position + new Vector3(0, .3f), p.thePlantRow, new Color(1f, .35f, .35f));
                        p.TakeDamage(200 + 10 * Modo.Oleada, Jefe.Cast<IDamageMaker>(), DamageType.Normal, PlantType.Nothing, false);
                    }
                    break;
            }
        }

        [HarmonyPatch(typeof(Zombie), nameof(Zombie.SetMindControl))]
        static class NoHipnotizable { [HarmonyPrefix] static bool Pre(Zombie __instance) => !EsJefe(__instance); }
    }
}

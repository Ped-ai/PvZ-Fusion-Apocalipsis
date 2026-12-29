using System;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(Apocalipsis.Mod), "Noche del Apocalipsis", "1.0.0", "Ped-ai")]
[assembly: MelonPriority(100)] // después de CustomizeLib

namespace Apocalipsis
{
    /// Ajustes del modo: cambia estos números y ejecuta compilar.sh
    static class Ajustes
    {
        public const int SolesIniciales = 500;
        public const int SolesPorOleada = 150;      // más 15 por cada oleada superada
        public const float PrimeraOleada = 25f;     // segundos para plantar antes de empezar
        public const float Descanso = 7f;           // segundos entre elegir la mejora y la oleada siguiente
        public const float LimiteOleada = 100f;     // si queda algún zombi rezagado, se sigue adelante
        public const int MaxZombis = 55;            // por oleada
        public const int CadaEvento = 5, CadaJefe = 10;
        public const int CosteBarajar = 100;        // se duplica cada vez dentro de la misma elección

        // Fuerza de cada oleada: cuántos "puntos" de zombis salen y cuánta vida tienen.
        public static int Puntos(int o) => (int)(3 + 3 * o + .35f * o * o);
        public static float Vida(int o) => (1f + .07f * (o - 1)) * (o > 20 ? (float)Math.Pow(1.05, o - 20) : 1f);
        public static int VidaJefe(int o) => (int)Math.Min(2e9, 9000 * Math.Pow(o / (double)CadaJefe, 1.8));
    }

    public class Mod : MelonMod
    {
        public override void OnUpdate()
        {
            try { Modo.Tick(); }
            catch (Exception e) { if (errores++ < 20) MelonLogger.Error(e.ToString()); }
#if PRUEBA
            try { Prueba.Tick(); } catch (Exception e) { if (errores++ < 20) MelonLogger.Error("Prueba: " + e); }
#endif
        }
        static int errores;

        [HarmonyPatch(typeof(GameAPP), nameof(GameAPP.LoadResources))]
        static class AlCargarRecursos
        {
            [HarmonyPostfix]
            static void Post()
            {
                try { Modo.Registrar(); MelonLogger.Msg("Modo registrado con el nivel " + Modo.Nivel); }
                catch (Exception e) { MelonLogger.Error("No se pudo registrar el modo: " + e); }
            }
        }
    }
}

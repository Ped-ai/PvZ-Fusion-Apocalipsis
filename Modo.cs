using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CustomizeLib.MelonLoader;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;
using InGameText = Il2CppCore.InGameText;

namespace Apocalipsis
{
    enum Fase { Preparar, Oleada, Elegir, Descanso }

    /// El nivel y su ciclo: preparar -> oleada -> elegir mejora -> descanso -> oleada...
    static class Modo
    {
        public const string Nombre = "Noche del Apocalipsis";
        public static int Nivel = -1, Oleada, Record, Bajas;
        public static Fase Fase;
        public static float Reloj;
        static int tablero;
        static float velocidad = 1f;
        static bool perdida;

        static string Archivo => Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, "Apocalipsis-record.txt");

        public static bool Activo => Nivel >= 0 && Board.Instance && GameAPP.theBoardType == Utils.CustomLevelType && GameAPP.theBoardLevel == Nivel;
        public static bool Eligiendo => Fase == Fase.Elegir && Activo;

        public static void Registrar()
        {
            if (Nivel >= 0) return;
            try { if (File.Exists(Archivo)) int.TryParse(File.ReadAllText(Archivo).Trim(), out Record); } catch (Exception e) { MelonLogger.Warning("Record: " + e.Message); }
            Nivel = CustomCore.RegisterCustomLevel(new CustomLevelData
            {
                Name = () => Nombre,
                Logo = Dibujo.Logo(),
                SceneType = SceneType.Night,
                BgmType = MusicType.Night,
                RowCount = 5,
                NeedSelectCard = true,
                Sun = () => Ajustes.SolesIniciales,
                WaveCount = () => 10,
                ZombieHealthRate = () => 1,
                ZombieList = () => new List<ZombieType> { ZombieType.NormalZombie, ZombieType.ConeZombie, ZombieType.BucketZombie, ZombieType.FootballZombie, ZombieType.Gargantuar }
            });
        }

        static void Reiniciar()
        {
            Oleada = 0; Bajas = 0; Fase = Fase.Preparar; Reloj = Ajustes.PrimeraOleada; perdida = false;
            Mejoras.Reiniciar(); Oleadas.Reiniciar(); Interfaz.Cerrar(); Efectos.Limpiar();
        }

        public static void Tick()
        {
            if (!Activo)
            {
                if (tablero != 0) { if (Fase == Fase.Elegir) Time.timeScale = velocidad; tablero = 0; Reiniciar(); }
                return;
            }
            var b = Board.Instance;
            int id = b.GetInstanceID();
            if (id != tablero) { tablero = id; Reiniciar(); }

            if (Fase == Fase.Elegir)
            {
                // El juego queda en pausa mientras se elige.
                Time.timeScale = 0f;
                GameAPP.theGameStatus = GameStatus.Pause;
                Interfaz.TickEleccion(b);
                return;
            }
            if (perdida || GameAPP.theGameStatus != GameStatus.InGame) { Interfaz.Marcador(false); return; }
            float dt = Time.deltaTime;
            Interfaz.Marcador(true);
            if (dt <= 0) return;

            Oleadas.Contar(b);
            Mejoras.Tick(b, dt);
            Efectos.Tick(dt);
            Reloj -= dt;
            switch (Fase)
            {
                case Fase.Preparar:
                case Fase.Descanso:
                    if (Reloj <= 0) Empezar(b);
                    break;
                case Fase.Oleada:
                    Oleadas.Tick(b, dt);
                    if (Oleadas.Terminada) Superada(b);
                    break;
            }
        }

        static void Empezar(Board b)
        {
            Oleada++;
            Fase = Fase.Oleada;
            Oleadas.Preparar(b, Oleada);
            Mejoras.AlEmpezarOleada(b);
        }

        static void Superada(Board b)
        {
            if (Oleada > Record)
            {
                Record = Oleada;
                try { File.WriteAllText(Archivo, Record.ToString()); } catch (Exception e) { MelonLogger.Warning("Record: " + e.Message); }
            }
            b.GetSun(Ajustes.SolesPorOleada + 15 * Oleada);
            velocidad = Time.timeScale > 0 ? Time.timeScale : 1f;
            Fase = Fase.Elegir;
            GameAPP.PlaySound(SoundType.Prize, .6f, 1f);
            Interfaz.Abrir(Mejoras.Sortear(3, Oleada % Ajustes.CadaJefe == 0));
        }

        public static void Elegida(Mejora m)
        {
            Interfaz.Cerrar();
            Time.timeScale = velocidad;
            GameAPP.theGameStatus = GameStatus.InGame;
            Fase = Fase.Descanso;
            Reloj = Ajustes.Descanso;
            Mejoras.Aplicar(Board.Instance, m);
        }

        public static void Texto(string s, float t = 4f) { if (InGameText.Instance) InGameText.Instance.ShowText(s, t, false); }

        // ---------- El juego no lanza sus oleadas ni da la partida por ganada ----------
        [HarmonyPatch(typeof(Board), nameof(Board.NewZombieUpdate))]
        static class SinOleadas { [HarmonyPrefix] static bool Pre() => !Activo; }

        [HarmonyPatch(typeof(BoardSpawner), nameof(BoardSpawner.SummonZombies))]
        static class SinInvocar { [HarmonyPrefix] static bool Pre() => !Activo; }

        [HarmonyPatch(typeof(Il2CppGameLevel.DefaultVictory), nameof(Il2CppGameLevel.DefaultVictory.Check))]
        static class SinTrofeo { [HarmonyPostfix] static void Post(ref bool __result) { if (Activo) __result = false; } }

        // Mientras se elige, los clics no llegan al jardín ni se abre el menú de pausa.
        [HarmonyPatch(typeof(Mouse), nameof(Mouse.Update))]
        static class SinRaton { [HarmonyPrefix] static bool Pre() => !Eligiendo; }

        [HarmonyPatch(typeof(CardUI), nameof(CardUI.OnMouseDown))]
        static class SinCartas { [HarmonyPrefix] static bool Pre() => !Eligiendo; }

        [HarmonyPatch(typeof(InGameUI), nameof(InGameUI.CheckPauseInput))]
        static class SinPausa { [HarmonyPrefix] static bool Pre() => !Eligiendo; }

        [HarmonyPatch(typeof(UIMgr), nameof(UIMgr.EnterLoseMenu))]
        static class AlPerder
        {
            [HarmonyPrefix]
            static void Pre(ref string reason)
            {
                if (!Activo) return;
                perdida = true;
                int hechas = Math.Max(0, Oleada - 1);
                reason = $"Sobreviviste {hechas} oleadas y cayeron {Bajas} zombis. Record: {Record}";
                MelonLogger.Msg("Fin de la partida: " + reason);
            }
        }
    }
}

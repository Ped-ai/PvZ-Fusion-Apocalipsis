# Noche del Apocalipsis: mod para Plants vs. Zombies Fusion 4.2

Un modo de juego nuevo: oleadas infinitas de noche, cada vez más fuertes. Al superar cada oleada eliges una de 3 mejoras. Los textos están en español.

## Descargar

**[⬇ Descargar Apocalipsis.dll (última versión)](../../releases/latest/download/Apocalipsis.dll)**

También puedes ver [todas las versiones](../../releases). El archivo solo no basta: sigue los pasos de [Instalar](#instalar).

## Cómo se juega

- Empiezas con 500 soles y 25 segundos para plantar.
- Tras cada oleada eliges una carta con un clic o con las teclas **1**, **2** y **3**. Con **R** barajas las cartas a cambio de soles.
- Hay 22 mejoras: comunes, raras, legendarias y malditas (dan mucho, pero también quitan).
- Cada 5 oleadas hay un evento: Luna de Sangre, Estampida, Gigantes o Tumbas Abiertas.
- Cada 10 oleadas sale un jefe: El Coloso, El Carnicero, El Verdugo y La Noche Eterna.
- Tu récord se guarda en `UserData/Apocalipsis-record.txt`.

## Instalar

Necesitas **PvZ Fusion 4.2** para PC. El juego no viene incluido.

1. Haz una copia de la carpeta del juego y de tus partidas (`%USERPROFILE%\AppData\LocalLow\LanPiaoPiao`).
2. Instala el [runtime de .NET 6](https://dotnet.microsoft.com/download/dotnet/6.0) (x64).
3. Instala [MelonLoader 0.7.3](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3) en la carpeta del juego.
4. Descarga [CustomizeLib.MelonLoader 4.2.0-ml.1](https://github.com/Hubtech280/CustomizeLib.Melonloader/releases/tag/v4.2.0-ml.1), descomprime el `.zip` y pon `CustomizeLib.MelonLoader.dll` en la carpeta `Mods`.
5. Descarga [`Apocalipsis.dll`](../../releases/latest/download/Apocalipsis.dll) y ponlo también en `Mods`.
6. Abre el juego. La primera vez tarda más.

El nivel está en el menú de desafíos (挑战模式), dentro de los niveles de mods (二创关卡).

Para quitarlo, borra `Apocalipsis.dll` de `Mods`.

## Compilar

Con el SDK de .NET 8 o posterior, y MelonLoader y CustomizeLib ya instalados y abiertos una vez en el juego:

```sh
dotnet build -c Release -p:GameDir="ruta/a/la/carpeta/del/juego"
```

Los ajustes del modo (soles, tiempos, dificultad) están al inicio de `Mod.cs`.

## Créditos

- PvZ Fusion es de LanPiaoPiao y su equipo. Plants vs. Zombies es de PopCap / EA. Este mod es de un fan, gratuito y sin relación con ellos.
- Usa [MelonLoader](https://github.com/LavaGang/MelonLoader) y [CustomizeLib.MelonLoader](https://github.com/Hubtech280/CustomizeLib.Melonloader).
- Programado con ayuda de Claude Code.

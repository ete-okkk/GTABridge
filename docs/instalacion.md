# Instalar GTABridge en GTA Vice City

> Para el jugador: qué copiar y dónde. Para **crear** un mod, [`build.md`](build.md) §7.

---

## 1. Requisitos

| | |
|---|---|
| Juego | GTA Vice City **1.0 EN** — `gta-vc.exe` de 3 088 896 bytes. No sirve la versión de Steam ni el *re-release*. |
| Runtime | .NET Framework **4.8** (Windows 10/11 ya lo trae). |
| Loader | Ultimate ASI Loader. La instalación de VC ya trae `vorbisFile.dll`, que carga todos los `*.asi` de la raíz: no hay que instalar nada más. |

El SDK comprueba el ejecutable al arrancar. Si no es exactamente VC 1.0 EN **no instala hooks ni
carga plugins**, y lo dice en el log: es intencionado, porque las direcciones están sacadas de ese
binario y en otro build el juego crashea en silencio.

---

## 2. Instalación

```
Grand Theft Auto Vice City\
├── gta-vc.exe
├── vorbisFile.dll                 ← Ultimate ASI Loader (ya venía con el juego)
├── GTABridgeLoader.asi               ← 1. el loader
└── GTABridge\                    ← 2. el runtime y los mods
    ├── GTABridge.dll
    ├── EasyHook.dll
    ├── EasyHook32.dll
    ├── EasyLoad32.dll
    ├── System.Buffers.dll
    ├── System.Collections.Immutable.dll
    ├── System.Memory.dll
    ├── System.Numerics.Vectors.dll
    ├── System.Runtime.CompilerServices.Unsafe.dll
    ├── MiMod.net.dll              ← 3. tus plugins
    └── logs\                      ← 4. se crea solo
```

1. Copia **`GTABridgeLoader.asi`** a la raíz del juego, junto a `gta-vc.exe`. Si usas el paquete
   NuGet, `dotnet build -t:Deploy` lo copia por ti (viaja dentro de `GTABridge.VC`); el resto es
   instalación manual.
2. Copia la carpeta **`GTABridge\`** con `GTABridge.dll`, `EasyHook*.dll` y los `System.*.dll`.
   Si instalas un mod ya compilado, todo eso viene en su zip; si compilas tú, lo deja
   `dotnet build -t:Deploy` (ver [`build.md`](build.md) §3).
3. Pon los plugins **en esa misma carpeta**, con nombre **`X.net.dll`** (el loader solo lee
   `*.net.dll`, además de fuentes `*.cs`/`*.vb` que compila en caliente).
   Las fuentes `.cs` en caliente usan **Roslyn** si la máquina tiene Visual Studio o el .NET SDK
   (admiten C# moderno); si no, se compilan con el compilador del Framework (C# 5) y el log lo
   avisa con la línea `in-memory C# compiler: …`. Para forzar un compilador concreto:
   `set GTABRIDGE_CSC=C:\ruta\a\csc.exe`.
4. Arranca **`gta-vc.exe` desde su carpeta** (doble clic; no vale un acceso directo cuyo directorio
   de trabajo sea otro, porque el loader resuelve `GTABridge\` relativo a él).

---

## 3. Comprobar que ha arrancado

Se abre una consola y se escribe un log en `GTABridge\logs\gtabridge-<fecha>.log`. La cabecera debe
parecerse a:

```
[GTABridge] version 1.0.0 | fingerprint: exact
[GTABridge] VC 10en | C:\...\gta-vc.exe | hooks: 10 | plugins: 2
[GTABridge]   loaded MiMod
```

| Línea | Significado |
|---|---|
| `hooks: 10` | Los eventos del SDK están enganchados. Correcto. |
| `hooks: 0` | El `.exe` no es VC 1.0 EN (o el *fingerprint* no coincide): **no se instala nada**. |
| `plugins: N` | Plugins cargados. `0` con un `*.net.dll` en la carpeta: el log dice por qué se omitió (juego equivocado, `MinSdk` mayor, `Id` desactivado…). |

Si el `.exe` es VC 1.0 EN pero está parcheado (no-CD, widescreen…), el SDK se niega por defecto.
Se puede permitir de forma explícita con `GTABRIDGE_ALLOWPATCHEDEXE=1`, aceptando el riesgo.

---

## 4. Problemas frecuentes

| Síntoma | Causa / solución |
|---|---|
| La consola sale **vacía** | Mira `%TEMP%\GTABridge.startup.log`: dice si `Init` llegó a correr. Si no existe, el problema es el loader o el directorio de trabajo. |
| `hooks: 0` | El ejecutable no es VC 1.0 EN. No hay nada que arreglar en el SDK. |
| El plugin no aparece en la lista | Comprueba el nombre (`X.net.dll`), que esté en `GTABridge\` y el `Game`/`MinSdk` de `[PluginInfo]`. |
| `Access denied` al desplegar | `gta-vc.exe` está abierto: ciérralo antes de copiar. |
| El juego crashea al arrancar | Arranca con `GTABRIDGE_SAFEMODE=1` (ni hooks ni plugins). Si así arranca, el culpable es un plugin: bisecciona con `GTABRIDGE_DISABLE=Id1,Id2`. |
| Crash con el mod *Windowed Mode* al cambiar de resolución | El overlay D3D8 está desactivado por defecto; si lo activaste, quitarlo (`GTABRIDGE_D3D8_OVERLAY=0` o `d3d8_overlay.off` junto a `GTABridge.dll`). El resto del SDK sigue funcionando. |

Variables de entorno útiles (todas opcionales):

| Variable | Efecto |
|---|---|
| `GTABRIDGE_LOGLEVEL=Debug` | Más detalle en el log (`Trace`/`Debug`/`Info`/`Warn`/`Error`). |
| `GTABRIDGE_LOG=0` | No escribe log a archivo. |
| `GTABRIDGE_CONSOLE=0` | No abre la consola. |
| `GTABRIDGE_CONSOLE_STYLE=plain\|color` | Presentación de la consola: `plain` sin colores ANSI, `color` los fuerza; `NO_COLOR` también los desactiva. |
| `GTABRIDGE_SAFEMODE=1` | No instala hooks ni carga plugins. |
| `GTABRIDGE_DISABLE=Id1,Id2` | Omite esos plugins (por `[PluginInfo(Id=...)]` o nombre de clase). |
| `GTABRIDGE_MINIDUMP=0` | No genera minidumps. |
| `GTABRIDGE_ALLOWPATCHEDEXE=1` | Permite un `.exe` parcheado con las mismas direcciones. |
| `GTABRIDGE_D3D8_OVERLAY=1` | Activa el overlay Direct3D 8 (**desactivado por defecto**; acepta `0`/`off`/`false` para forzarlo off). Ver `D3D8Overlay.md`. |

Los logs viven en `GTABridge\logs\` (se conservan los 10 últimos). Ante un crash nativo
(`0xC0000005`) se crea `logs\crash-<fecha>\` con `dump.dmp`, el log de la sesión y los *breadcrumbs*;
para reportarlo sigue [`reportar-bug.md`](reportar-bug.md).

---

## 5. Desinstalar

Borra `GTABridgeLoader.asi` y la carpeta `GTABridge\`. No se toca nada más del juego.

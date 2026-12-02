# CrashTest — comprobar el diagnóstico en partida

Plugin de prueba de la **Fase 0**. No es un mod de ejemplo ni forma parte del SDK: sirve para
verificar, con el juego delante, que un fallo nativo deja en disco lo que el sistema de
diagnóstico promete dejar.

> **Usarlo sólo en una instalación de pruebas.** Su único propósito es cerrar el juego.

## Qué hace

| Tecla | Acción | Qué debe pasar |
|---|---|---|
| `Ctrl + F6` | Llama a la dirección `0x00000004` (puntero inválido) | El juego muere con `0xC0000005` y aparece `logs\crash-<fecha>\` con `dump.dmp`, `context.txt` y `session.log`. En `context.txt` el último breadcrumb es `CrashTest: Ctrl+F6, antes de la llamada a 0x00000004`. |
| `Ctrl + F7` | Escribe un `ERROR` | El juego **sigue vivo**; el log trae la sección de breadcrumbs volcada por ese `ERROR`. |
| `CRASHTEST_AUTO=20` | Crashea solo a los 20 s **de partida cargada** | Igual que `Ctrl+F6`, pero sin pulsar nada. |
| `CRASHTEST_AUTO=0` | Crashea en el constructor del plugin | Prueba del volcado sin cargar partida (ver nota). |

Las teclas llevan el modificador `Ctrl` a propósito: `F6`/`F7` solas son del spawner de vehículos.

> **`Ctrl+F6` sólo funciona con la partida cargada**, no en el menú: el tick del SDK (`GameTicking`)
> corre dentro del bucle de juego, y en el front-end no se ejecuta. Si necesitas probar el volcado
> sin entrar a jugar, usa `CRASHTEST_AUTO=0`, que crashea desde el constructor del plugin.

## Compilar

Con el SDK ya compilado (`GTASDKNET\bin\Debug\GTASDKNET.dll`):

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\Roslyn\csc.exe" `
  /nologo /platform:x86 /target:library /out:CrashTest.net.dll `
  /r:"..\..\GTASDKNET\bin\Debug\GTASDKNET.dll" /r:System.Windows.Forms.dll CrashTest.cs
```

## Instalar

Copia `CrashTest.net.dll` a la carpeta de plugins, con el resto de mods:

```
…\Grand Theft Auto Vice City\GTASDK.NET\CrashTest.net.dll
```

Al arrancar, el log debe decir:

```
[GTASDK.NET]   loaded CrashTest.CrashTestPlugin [1.0.0]
```

## Comprobar el resultado

1. `Ctrl + F6` dentro del juego.
2. El proceso se cierra. Mira `GTASDK.NET\logs\`:

   ```
   logs\
     crash-2026-12-01_21-00-00\
       dump.dmp        ← volcado real (decenas o cientos de KB, nunca 0 bytes)
       context.txt     ← SDK, build, plugins y breadcrumbs
       session.log     ← copia del log de esa sesión
   ```

3. `dump.dmp` se abre con WinDbg/Visual Studio; `context.txt` se lee sin herramientas.

Si `dump.dmp` pesa **0 bytes**, el volcado falló: `context.txt` dirime entre «no se pudo escribir»
y «dbghelp falló» (con el código de error). Ese fichero es el que hay que adjuntar en un reporte,
junto al log de la sesión.

## Desinstalar

Borra `GTASDK.NET\CrashTest.net.dll` (y `CrashTest.net.pdb` si está). No deja nada más.

## Por qué no se puede «probar a ver si peta» desde .NET

Una violación de acceso es una *corrupted state exception*: en .NET 4 el runtime la deja escapar
aunque haya `try/catch` alrededor del suscriptor del evento. Por eso este plugin no intenta
capturar nada — sólo marca un breadcrumb antes de la llamada y deja que el VEH del SDK haga su
trabajo. Es exactamente el mismo camino que seguirá el fallo real de un mod.

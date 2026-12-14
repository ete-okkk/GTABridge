# Cómo reportar un fallo de GTABridge

Este documento existe por una razón concreta: **un fallo del SDK casi nunca deja un mensaje**.
El juego llamó a una dirección de memoria equivocada y Windows cerró el proceso con
`0xC0000005` (violación de acceso). En .NET 4 esa excepción es una *corrupted state exception*:
`try/catch` **no** la captura, así que no hay pila, ni mensaje, ni pista.

Lo único que sobrevive a ese cierre es lo que se escribió en disco **antes**. Por eso el SDK
escribe un log y guarda las últimas acciones (breadcrumbs). Un reporte sin esos ficheros es
«se me cierra el juego» y no se puede investigar; con ellos se suele llegar a la línea exacta.

---

## 1. Antes de nada: los tres ficheros

| Qué | Dónde | Para qué sirve |
|---|---|---|
| **Log de la sesión** | `<carpeta de plugins>\logs\gtabridge-<fecha>.log` | Versión del SDK, build detectado, plugins cargados, avisos y las últimas acciones antes del fallo |
| **Carpeta de crash** | `<carpeta de plugins>\logs\crash-<fecha>\` | Solo si el proceso murió: `dump.dmp`, `context.txt`, `session.log` |
| **Traza de arranque** | `%TEMP%\GTABridge.startup.log` | Solo si el juego ni siquiera llegó a crear el log (arranque roto) |

Si no existe el log y sí la traza, el problema está en el arranque (loader o directorio de
trabajo). Si no existe ninguno de los dos, `GTABridge` no llegó a ejecutarse: el juego se lanzó
desde un directorio de trabajo distinto al suyo, o falta el `.asi`.

La carpeta se conserva con los **10 últimos** logs; los crash-* no se borran solos.

---

## 2. Subir el detalle del log

Por defecto el log escribe `Info`, `Warn` y `Error`. Para un reporte conviene arrancar una vez
con más detalle:

```bat
REM desde la carpeta del juego, en la misma consola
set GTABRIDGE_LOGLEVEL=Debug
gta-vc.exe
```

Para dejarlo fijo sin tocar el sistema, crea un `gtabridge.bat` junto a `gta-vc.exe` con esas dos
líneas.

---

## 3. Aislar el culpable sin borrar nada

Casi todos los fallos son de un mod, no del SDK. Hay dos interruptores para separarlos en una
sola ejecución:

| Variable | Efecto |
|---|---|
| `GTABRIDGE_SAFEMODE=1` | Carga el SDK, detecta el build, **no instala hooks ni carga plugins**. |
| `GTABRIDGE_DISABLE=MiMod,OtroMod` | Carga todo **menos** esos plugins. Acepta `Id` del `[PluginInfo]`, nombre de clase o nombre completo. |

Procedimiento:

1. `GTABRIDGE_SAFEMODE=1` → ¿arranca y se juega bien?
   - **Sí**: el problema es un plugin o un hook. Sigue al paso 2.
   - **No**: el problema es el SDK o la instalación. Reporta con el log de safemode.
2. `GTABRIDGE_DISABLE=` con la mitad de los mods → ¿desaparece el fallo? Acota hasta dar con uno.
3. Con un único mod activo, reproduce el fallo.

Cada plugin omitido deja una línea explícita en el log; nunca se omite en silencio:

```
WARN  [GTABridge]   skipped MyMod.MyPlugin (disabled by GTABRIDGE_DISABLE (VCTerritory))
```

---

## 4. Todas las variables de entorno

| Variable | Valores | Por defecto |
|---|---|---|
| `GTABRIDGE_LOG` | `0` desactiva el fichero | activo |
| `GTABRIDGE_LOGLEVEL` | `Trace`, `Debug`, `Info`, `Warn`, `Error` | `Info` |
| `GTABRIDGE_LOGDIR` | ruta alternativa para los logs | `<plugins>\logs` |
| `GTABRIDGE_CONSOLE` | `0` no abre ventana de consola | ventana abierta |
| `GTABRIDGE_CONSOLE_STYLE` | `plain` quita los colores ANSI, `color` los fuerza; `NO_COLOR` también los quita | automático |
| `GTABRIDGE_SAFEMODE` | `1` sin hooks ni plugins | desactivado |
| `GTABRIDGE_DISABLE` | lista separada por comas | vacío |
| `GTABRIDGE_MINIDUMP` | `0` no escribe volcado | volcado activo |
| `GTABRIDGE_D3D8_OVERLAY` | `1`/`on`/`true` activa el overlay D3D8; `0`/`off`/`false` lo fuerza off | desactivado |
| `GTABRIDGE_ALLOWPATCHEDEXE` | `1` instala hooks aunque el `.exe` no coincida con el build de referencia | desactivado |

---

## 4 bis. «El log dice que no carga nada»

Si el log contiene:

```
WARN  [GTABridge] the executable does not match the reference VC 1.0 EN build
WARN  [GTABridge] ... NO HOOKS and NO PLUGINS will be loaded.
```

significa que el SDK **no puede demostrar** que el ejecutable sea VC 1.0 EN (3 088 896 bytes,
PE checksum `0x2F4042`) y, por seguridad, no instala nada. Todas las direcciones que usa el SDK
son direcciones absolutas de ese build: engancharlas en otro es la forma de acabar en un
`0xC0000005` sin diagnóstico.

Es el caso normal de un **`.exe` parcheado** (no-CD, widescreen, cambio de resolución por
parche): conserva las direcciones y solo cambia el tamaño/checksum. Si sabes que es VC 1.0 EN
parcheado, arranca una vez con:

```bat
set GTABRIDGE_ALLOWPATCHEDEXE=1
gta-vc.exe
```

Y si el juego se cierra, quita esa variable antes de reportar: es lo primero que se descarta.

**No** lo uses para «probar a ver si funciona» con otra versión del juego (1.1, Steam, pirata
con otro ejecutable): las direcciones son distintas y el fallo estará garantizado.

---

## 5. Qué adjuntar en el reporte

Adjunta **siempre**:

- el `gtabridge-<fecha>.log` de la sesión que falló (no una sesión posterior);
- la carpeta `crash-<fecha>\` completa si existe (`context.txt` ya incluye SDK, build, plugins y
  los últimos breadcrumbs; `dump.dmp` permite ver la pila exacta);
- los `.net.dll` de los mods que estaban cargados, o su versión exacta;
- si el fallo depende de una acción: qué tecla, qué menú, qué misión, qué vehículo.

Y **describe la secuencia**: «pulso F10 delante de la playa, aparece el territorio, a los 2
segundos se cierra». Un fallo reproducible en 3 pasos se arregla; «a veces se cierra» no.

No adjuntes capturas de pantalla del log: es texto y se puede buscar en él.

---

## 6. Si no hay carpeta de crash

Si el proceso murió sin dejar `crash-*`, mira en `context.txt`… que no existirá. En ese caso el
log sí debería tener las últimas líneas. Si el log termina a media línea, el fallo fue un
`0xC0000005` sin manejador: indica la última línea y el mod que se estaba usando.

Si el juego se **congela** (no se cierra), no habrá crash: activa `GTABRIDGE_LOGLEVEL=Debug` y
repite; las últimas líneas dicen qué se estaba ejecutando.

---

## 7. Cómo entra un fallo en el SDK (flujo de trabajo)

1. **Detectas** el fallo jugando. No hace falta que nadie lo reproduzca en ese momento: apunta
   la hora y guarda el log y la carpeta de crash.
2. **Acumulas**: junta varios fallos en una lista (qué mod, qué versión, qué secuencia, qué
   ficheros). Un reporte por fallo, pero un envío por tanda.
3. **Envías la tanda**. Con el log y el `context.txt` se sabe qué mod, qué versión y qué acción.
4. **Se revisa**: se reproduce, se localiza la dirección o el layout equivocado y se corrige.
5. **Se publica una versión nueva** con el arreglo. El log de la sesión nueva indica la versión
   del SDK, así que un reporte posterior siempre se puede situar en el tiempo.

Un fallo que no se puede reproducir con el log **no se descarta**: se anota con la versión y se
vigila si reaparece con más datos.

---

## 8. Plantilla de reporte

```
Fallo:          (una frase)
SDK:            (línea "[GTABridge] version ..." del log)
Juego/build:    (línea "[GTABridge] ... | hooks: N | plugins: N")
Plugins:        (línea "[plugins] ...")
Reproducible:   siempre / a veces / una vez
Pasos:          1. ... 2. ... 3. ...
Esperado:       ...
Ocurre:         ...
Adjuntos:       gtabridge-....log, crash-...\, mods .net.dll
Probado además: safemode=1 (arranca / no arranca), disable=... (desaparece / no)
```

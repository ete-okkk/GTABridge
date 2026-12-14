# Herramientas de desarrollo

> Esta página es para quien trabaja **dentro del repositorio**. Ninguna de estas herramientas viaja
> en el release: el zip de jugador solo lleva `GTABridgeLoader.asi` y la carpeta `GTABridge\` con
> el runtime. Los proyectos de prueba de la raíz se quedan en el árbol de desarrollo y no se
> documentan como ejemplos ni se publican.

## Compilar y probar

| Herramienta | Qué hace |
|---|---|
| `GTABridge.Tests/` | Tests xUnit fuera del juego: memoria, layouts, SCM, manifiesto, settings, diagnósticos y asignaciones. Lo que necesita `gta-vc.exe` se salta si no está. |
| `GTABridge.Smoke/` | Plugin interno de verificación **en partida**. Cuenta eventos por frame, comprueba el overlay, crea un vehículo de cada subtipo, valida `CMessages`, mide asignaciones y crea/lee/modifica/borra las familias con entidad dentro de un `MissionScope`. Se activa con `GTABRIDGE_SMOKE=1` o **F7** y deja `SMOKE OK`/`SMOKE FAIL`; con `GTABRIDGE_SMOKE=guided` imprime un checklist y registra la evidencia de guardar/cargar, cutscene y Wasted/Busted. **No se incluye en el release.** |
| `tools/CrashTest/` | Fuerza una AV nativa para verificar logs, breadcrumbs y minidump. **Solo en una instalación de pruebas.** |
| `mimenu` (externo, `C:\Users\ete\Documents\GTABridge\mimenu`) | Menú y cola de pruebas en partida: pestaña **Tests**, un botón, 10 s entre pruebas y PASS persistido. El contrato para añadir una prueba está en [`pruebas-mimenu.md`](pruebas-mimenu.md). |

## Generadores

| Herramienta | Qué hace |
|---|---|
| `tools/Generator/` | Genera `GTABridge/Generated/ViceCity` desde `tools/Generator/spec/*.json`. `--check` en CI. |
| `tools/CommandGen/` | Genera el catálogo de `GTABridge.Gameplay` (tabla de 1.436 nativos, enums, modelos, zonas, GXT, documentación y `coverage.json`). `--check` y `--self-test` en CI. |
| `docs/web/tools/gen-api.js` | Genera `docs/web/api.json` y `docs/web/content/api-data.js` desde el código C#. `node docs\web\tools\gen-api.js`. |
| `docs/web/tools/gen-text.js` | Genera el espejo en texto de la web (`llms.txt`, `llms-core.txt`, `llms-full.txt`, `md/`) para lectores sin JavaScript y agentes de IA; los ficheros que no caben en una lectura de URL se parten. `node docs\web\tools\gen-text.js`. |

## GTABridge Studio

`tools/Studio/` es la aplicación de escritorio que crea, compila, despliega y lanza plugins sin
terminal. Se publica aparte con `.\pack-studio.ps1` y su zip es un asset más del release del SDK
(`GTABridge.Studio-<versión>.zip`). No forma parte del runtime que se copia al juego.

## GTABridge Designer

`tools/Designer/` es el host de diseño de formularios GTABridge (x86, net48). Se publica con
`.\pack-designer.ps1` y su zip (`GTABridge.Designer-<versión>.zip`) es otro asset del release. Studio
lo abre con el botón *Diseñar*; también se puede ejecutar a mano:

```powershell
tools\Designer\GTABridge.Designer\bin\Debug\GTABridge.Designer.exe --project <mod.csproj> --form <Form.Designer.cs>
```

## Flujo de desarrollo

```powershell
dotnet build GTABridge.Managed.slnf              # SDK + tests + smoke + herramientas
dotnet build GTABridge.Managed.slnf -c Release   # Release
dotnet test GTABridge.Tests\GTABridge.Tests.csproj
.\dev.ps1                                         # vigila, compila, despliega y relanza
```

`GTABridge.Managed.slnf` deja fuera el loader C++/CLI y los ejemplos congelados de III/SA. El
loader se compila aparte con MSBuild de Visual Studio cuando cambia el arranque; el binario
precompilado vive en `GTABridgeLoader/prebuilt/`.

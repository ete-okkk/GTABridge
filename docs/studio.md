# GTABridge Studio — plan de implementación

> **Estado:** **P0, P1 y P2 implementados** (`tools/Studio/`, 158 tests, `pack-studio.ps1` y CI).
> La integración con **GTABridge Designer** (botón *Diseñar*, D1.8) está hecha y el diseñador quedó
> verificado de punta a punta (D1.9, 2026-12-09): editar el formulario, guardar, `dotnet build
> -t:Deploy` y abrirlo con NUM9 en el juego. **UiKit 0.2.0** (D1.10) añade `UiTabControl` con
> páginas reales: en el diseñador se cambia de pestaña con un click y cada página se edita en el
> lienzo, sin que guardar escriba `Visible` ni el orden Z. **UiKit 0.3.0** da a cada control colores
> propios (superficie, borde, texto, acento, pista y pomo) y al menos tres estilos nuevos por
> control; **UiKit 0.4.0** añade relleno, hover, pulsación, selección, halo, sombra y luz por
> control y animaciones configurables (`AnimationEnabled`, `AnimationDuration`,
> `AnimationEasing`). Studio localiza el
> ejecutable x86, elige el `*.Designer.cs` del proyecto y lo abre con `--project`/`--form`.
> P0 se verificó en partida desde una instalación limpia: `version 1.0.1 | fingerprint: exact
> | hooks: 11`, `loaded Demo`/`MiPlugin`, ped con M4 y `MissionScope('Demo') cerrado: 2 entidades,
> 1 modelos`, sin AV (`gtabridge-2026-12-05_181703.log`, `_181850.log`, `_182344.log`); CI verde
> (run `47577504123`). P1 se verificó en la GUI con un proyecto temporal: activar/desactivar
> `test.net.dll`, una línea `ERROR`/`0xC0000005` en el tail con el resumen actualizado, el marcador
> de `dev.ps1` y el cambio `1.0.1 -> 1.* -> 1.0.1` con restore real. P2 (2026-12-06) añade la
> galería de ejemplos, la comprobación de actualizaciones, el tema oscuro, el cambio de idioma
> castellano/inglés y la persistencia de ambos en `projects.json`; se verificó en la GUI con
> capturas reales (página `/studio/`). La 0.3.1 convierte la galería en esqueletos mínimos y hace
> que *Vacío* escriba su propio `Plugin.cs`; la **0.4.0** deja elegir la base de ese esqueleto:
> `Plugin` (`VCPlugin, IPlugin`) o `Script` (corrutina con `Main`).
> **Versión:** Studio `0.4.0` (`0.1.0` P0, `0.2.0` P1, `0.2.1` arreglo de *Añadir existente*,
> `0.3.0` P2, `0.3.1` plantilla/ejemplos mínimos y `0.4.0` base `Plugin`/`Script`), con versionado
> **independiente** del SDK.
> **Estado del bloque:** cerrado; el resumen está en [`TASKS.md`](../TASKS.md). Este documento
> explica el diseño, las decisiones y los criterios de cierre.
> **El alcance del SDK no cambia:** Vice City 1.0 EN. GTA III y San Andreas siguen **congelados**
> (`IIIExample/`, `SAExample/`, `GTABridge/III`, `GTABridge/SanAndreas` no se tocan).

## 1. Qué es y qué no es

GTABridge Studio es una aplicación de escritorio (WinForms) que hace con botones lo que hoy se hace
con `dotnet new`, `local.props` y `dotnet build -t:Deploy`, y que además administra la lista de
plugins del usuario.

**Hace:**

- Crear un plugin desde la plantilla con nombre, autor, carpeta, juego y **versión del paquete**.
- Listar los plugins que el usuario ya tiene y compilar, desplegar y lanzar cada uno.
- Resolver las fricciones reales: juego en `Program Files` (UAC), juego abierto (DLL bloqueado),
  caché de NuGet con la versión vieja y consola del log tapando el juego.
- Abrir el proyecto en el editor configurado: VS Code, Visual Studio 2022/2026, Zed, el Explorador
  u otro ejecutable indicado en Ajustes.
- **Diseñar**: abrir GTABridge Designer (x86) en el formulario del proyecto seleccionado. El
  diseñador es un zip aparte del release; Studio solo lo localiza y lo lanza. Con un
  `UiTabControl` seleccionado, sus menús **Control** y contextual ofrecen **Add page**,
  **Remove page** y **TabPages...** para agregar, quitar, renombrar y reordenar pestañas; el
  contenido de cada página se edita en el lienzo.

**No hace:**

- No sustituye a la CLI ni a `dev.ps1`: la documentación sigue enseñando los comandos.
- No compila por su cuenta: ejecuta `dotnet` y muestra su salida.
- No edita código ni carga los assemblies del plugin: para los formularios delega en GTABridge
  Designer, que es un proceso x86 independiente.
- No soporta GTA III ni San Andreas, y no instala el juego.
- No requiere el repositorio del SDK: funciona contra nuget.org.

## 2. Decisiones cerradas (2026-12-05)

| Tema | Decisión |
|---|---|
| Nombre | **GTABridge Studio** (`GTABridge.Studio.exe`, carpeta `tools/Studio/`). |
| III / SA | El combo los muestra **deshabilitados** con el motivo («solo VC 1.0 EN; congelados»). No se genera nada para ellos. |
| Distribución | **Solo zip en el release** de GitHub (`GTABridge.Studio-<ver>.zip`). Sin `dotnet tool`. |
| Versión del paquete | La **parchea Studio** en el `.csproj` generado (`1.*` → `1.0.1`). La plantilla no cambia. |
| Versionado | **Independiente**: `0.1.0` para P0, `0.2.0` para P1, `0.2.1` para el arreglo de *Añadir existente*, `0.3.0` para P2, `0.3.1` para la plantilla y los ejemplos mínimos y `0.4.0` para la base `Plugin`/`Script`; no se ata a la versión del SDK. |
| UI | WinForms. Castellano e inglés desde 0.3.0, con los textos en `Localization` (claves ES/EN) y tema claro/oscuro. |
| Runtime | `net8.0-windows` **framework-dependent** con `RollForward=LatestMajor` (mismo patrón que `tools/Generator`). |
| Elevación | Studio no pide admin por defecto; solo si la carpeta del juego no es escribible. |

## 3. Requisitos

- Windows 10/11 x64.
- **.NET SDK 8 o superior** (el mismo que hace falta para compilar un plugin). Studio lanza
  `dotnet build`; si falta el SDK, no sirve de nada, así que no se empaqueta el runtime.
- GTA Vice City **1.0 EN** ya instalado. Studio no lo instala ni lo distribuye.
- Sin permisos de administrador, salvo que el juego esté en `Program Files` (ver §7.1).

## 4. Arquitectura

```
tools/Studio/
  GTABridge.Studio.Core/       net8.0, sin UI: lógica y contratos
  GTABridge.Studio/            net8.0-windows, WinForms, referencia a Core
  GTABridge.Studio.Tests/      net8.0, xUnit
pack-studio.ps1
```

- **Fuera de `GTABridge.Managed.slnf`**, como `tools/Generator`: no contamina el build net48/x86.
- El `Directory.Build.props` de la raíz impone `net48`/`x86`/C# 7.3 a todo proyecto SDK-style. Los
  tres proyectos de Studio lo **sobrescriben en su `.csproj`**, igual que `tools/Generator`:
  `TargetFramework`, `PlatformTarget=AnyCPU`, `LangVersion=latest`, `Version=0.2.1`,
  `AssemblyName=GTABridge.Studio`.
- El target `Deploy` de `Directory.Build.targets` es inerte sin `GTABridgeDeploy=true`; no afecta.
- **Formularios en código** (sin `.Designer.cs`): el diff es revisable y no hay ficheros generados
  por el diseñador.
- Todo el trabajo de `dotnet` va por `ProcessStartInfo.ArgumentList` (rutas con espacios sin
  comillas manuales) y `async/await`; la UI se bloquea durante el trabajo y hay **Cancelar**
  (`Process.Kill(entireProcessTree: true)`).

### Capas

| Proyecto | Responsabilidad |
|---|---|
| `Core` | Catálogo de versiones, parcheo del `.csproj`, `local.props`, almacén de proyectos, validación del juego, lanzador de `dotnet` y del editor. Sin referencias a WinForms. |
| `Studio` | Una ventana principal, asistente de creación y ajustes. Solo pinta y delega. |
| `Tests` | xUnit sobre `Core`. No necesita el juego ni la red. |

## 5. Flujo de creación de un plugin

El asistente ejecuta estos pasos en orden. Si uno falla, se detiene y muestra la salida real de
`dotnet` (no un mensaje genérico).

1. **Validar el nombre**: nombre de assembly válido (`[A-Za-z_][A-Za-z0-9_.]*`), sin chocar con
   `GTABridge`. La salida será `<Nombre>.net.dll`.
2. **Resolver la carpeta**: `<padre>\<Nombre>`. Si existe y no está vacía, preguntar
   (usar otra / cancelar); nunca `--force` en silencio. Por defecto el padre es
   `%USERPROFILE%\Documents\GTABridge`.
3. **Comprobar `dotnet`**: `dotnet --version` ≥ 8. Si falta, mensaje bloqueante con el enlace de
   descarga del SDK (Studio no puede seguir).
4. **Instalar la plantilla de la misma versión**:
   `dotnet new install GTABridge.VC.Templates::<versión>` cuando esa versión exista en el feed. Si no
   existe, instalar la última y avisar. Si no hay red y ya hay una plantilla instalada
   (`dotnet new list gtabridge`), usarla con aviso; si no hay ninguna, abortar con instrucciones.
   **Por qué la misma versión:** plantilla y SDK se publican en pareja y el código generado usa la
   API de esa versión. Plantilla nueva + SDK viejo puede no compilar.
5. **Validar el juego**: `gta-vc.exe` en la carpeta elegida (si el usuario elige la raíz del juego,
   la carpeta de plugins es `<juego>\GTABridge`). Avisar si el tamaño no es `3.088.896` («puede no
   ser 1.0 EN»); la comprobación fina la hace el SDK y sale en el log como `fingerprint: exact`.
6. **Permisos**: probar crear `<plugins>\` (si falta) y un temporal dentro; borrarlo. Si da
   `UnauthorizedAccessException`, ofrecer elevar (ver §7.1).
7. **Juego abierto**: `Process.GetProcessesByName("gta-vc")`. Ofrecer «cierro el juego, despliego y
   lo relanzo» con aviso de guardar partida. Cierre limpio (`CloseMainWindow`, 5 s, luego `Kill`).
8. **Generar**:
   ```
   dotnet new gtabridge-plugin -n <Nombre> --Author "<autor>" -o "<padre>\<Nombre>"
   ```
9. **Fijar la versión** en `<Nombre>.csproj`: localizar
   `<PackageReference Include="GTABridge.VC" Version="1.*" />` y escribir la versión elegida. Si no
   se encuentra la línea, **error claro** (la plantilla cambió) y dejar el proyecto sin tocar.
10. **Escribir `local.props`** con `GTABRIDGE_GAME_FOLDER = <juego>\GTABridge` (XML válido, escape de
    `&`, UTF-8).
11. **Compilar y desplegar**: `dotnet build "<csproj>" -t:Deploy -v:minimal`.
12. **Verificar la versión resuelta**: `dotnet list "<csproj>" package --format json` (SDK 8+) o
    parseo de la salida de texto. Si la resuelta no es la fijada, limpiar la caché HTTP y reintentar
    una vez (ver §7.3).
13. **Añadir al almacén** y, según lo elegido, abrir el editor o lanzar el juego.

Los comandos exactos que va a ejecutar se muestran en el asistente antes de pulsar *Crear*, para que
el usuario aprenda el camino CLI.

## 6. Selección de la versión del paquete

- **Fuente:** `https://api.nuget.org/v3-flatcontainer/gtabridge.vc/index.json` (público, sin auth).
- **Por defecto:** «Última (1.\*)», que es lo que hace la plantilla. La lista se cachea en
  `%LOCALAPPDATA%` para poder usarla sin red.
- **Manual:** campo de texto para escribir una versión concreta (útil sin red o para pruebas).
- **Anotaciones conocidas:** `1.0.0` se muestra como **no recomendada** (bug de EasyHook en
  instalación limpia, corregido en 1.0.1). El feed no expone «deslistada» en el índice; no se hace
  una petición por versión.
- **Qué se escribe:** `Version="<elegida>"` exacta, o `1.*` si se eligió «última».
- **Cambiar la versión de un proyecto existente:** botón *Cambiar versión* (P1, §13). Parchea el
  `.csproj` conservando BOM/CRLF, restaura, verifica la versión resuelta y revierte si algo falla.

## 7. Fricciones del entorno (y cómo se resuelven)

### 7.1 Juego en `Program Files` (UAC)

La carpeta de plugins no es escribible sin elevación en una instalación típica. Cuando la prueba de
permisos falla:

1. Diálogo con dos salidas: *Reiniciar Studio como administrador* o *Elegir otra carpeta*.
2. Al elevar: guardar el estado del asistente en `%TEMP%\GTABridge.Studio\pending-create.json` y
   relanzar con `runas` y `--resume <ruta>`. Si el proceso actual es `dotnet.exe` (desarrollo), el
   relanzamiento es `dotnet "<assembly>" --resume <ruta>`.
3. La instancia elevada recupera el estado, continúa el paso pendiente y borra el fichero.

### 7.2 Juego abierto

`Deploy` falla si `gta-vc.exe` corre (DLL bloqueado). Studio detecta el proceso y ofrece cerrarlo,
desplegar y relanzarlo. Nunca mata el juego sin preguntar.

### 7.3 Caché de NuGet con la versión vieja

Tras publicar un parche, `dotnet restore` puede seguir resolviendo la versión anterior desde la
caché HTTP (pasó de verdad con 1.0.0 → 1.0.1). Si la versión resuelta no coincide con la fijada:

```
dotnet nuget locals http-cache --clear
dotnet restore "<csproj>" --force-evaluate
```

y se repite el build una vez. Si sigue sin coincidir, se avisa con la versión real.

### 7.4 La consola del SDK tapa el juego

Al lanzar el juego desde Studio se define `GTABRIDGE_CONSOLE=0` por defecto; el log sigue en
`<juego>\GTABridge\logs\`. Hay una casilla en Ajustes para mostrar la consola.

### 7.5 Rutas, espacios y acentos

Siempre `ArgumentList`; nunca concatenar la línea de comandos. La salida de `dotnet` se lee como
UTF-8.

### 7.6 SmartScreen

El `.exe` no está firmado. La primera ejecución mostrará «Windows protegió tu PC». Se documenta; no
hay certificado de firma.

## 8. Pantallas

### 8.1 Ventana principal

- Lista de proyectos (`ListView` detalles): nombre, carpeta, versión fijada, desplegado sí/no y
  fecha del último build.
- Botones: *Nuevo*, *Añadir existente*, *Compilar*, *Desplegar*, *Compilar y desplegar*, *Jugar*,
  *Dev loop*, *Abrir carpeta*, *Abrir en el editor*, *Cambiar versión*, *Quitar*, *Ajustes*. La
  barra hace *wrap* a varias filas si la ventana es estrecha.
- *Añadir existente* abre un menú (`.csproj` o carpeta). El menú se crea **una vez** por ventana y
  se libera con el formulario: no se hace `Dispose` en `Closed` porque, desde
  `System.Windows.Forms` 9, el cierre del desplegable sigue usando el menú y lanza
  `ObjectDisposedException` (la regresión que corrige la 0.2.1).
- Panel inferior con la salida de `dotnet` en streaming, *Cancelar* y la duración del último paso.
- Barra de estado con la versión de `dotnet` detectada y el estado del último comando.
- Doble clic en una fila abre el proyecto en el editor.
- Dos pestañas: **Proyectos** (lo anterior) y **Juego** (§8.4).

### 8.2 Asistente de nuevo plugin

Nombre, autor, carpeta padre, carpeta de GTA, versión del paquete (combo + manual), **base del
plugin** (`Plugin` = `VCPlugin, IPlugin` o `Script` = corrutina con `Main`) cuando el ejemplo es
*Vacío*, ejemplos, resumen de los comandos y *Crear*. Al terminar: *Abrir en el editor* / *Jugar* /
*Cerrar*. La base solo se elige para *Vacío*: misión, vehículo y HUD son siempre `Script`.

### 8.3 Ajustes

Carpeta de GTA por defecto, editor (auto / VS Code / Visual Studio / Zed / otro / Explorador),
ruta opcional al ejecutable del editor, ruta opcional a `GTABridge.Designer.exe` y consola del SDK
sí/no.

- **Ruta al ejecutable:** si se rellena, *Abrir en el editor* usa siempre ese `.exe` (por ejemplo
  `Code.exe`, `devenv.exe` o `zed.exe`). Vacía = detección automática (PATH, instalación de VS Code o
  Zed y `vswhere`, que incluye VS 2026). *Detectar* propone la ruta encontrada; `...` permite
  elegirla a mano. «Otro» exige ruta y no se usa con el Explorador.
- **Diseñador:** ruta opcional a `GTABridge.Designer.exe` (archivo o carpeta). Vacía = se busca junto
  a Studio, en una carpeta `Designer`, en el `PATH` y en el build del repositorio. El botón *Diseñar*
  abre el único `*.Designer.cs` del proyecto o pregunta cuál cuando hay varios; `bin` y `obj` se
  ignoran.

### 8.4 Pestaña «Juego» (P1)

Usa la carpeta del juego del proyecto seleccionado (su `local.props`; si no hay proyecto, la de
Ajustes). Primero comprueba que exista `gta-vc.exe` y muestra la ruta.

- **Plugins desplegados:** lista los `*.net.dll` de `<juego>\GTABridge\` y los `*.net.dll.disabled`.
  Solo aparecen esos; las fuentes `.cs`/`.vb` que el loader compila en caliente no se listan.
- **Activar/Desactivar:** renombra `X.net.dll` ↔ `X.net.dll.disabled` (no borra nada). Si el juego
  está abierto, avisa y lo cierra antes de tocar el archivo; el cambio se aplica al volver a
  arrancarlo.
- **Abrir carpeta del juego** y **Abrir logs**.
- **Tail del log:** sigue el `gtabridge-*.log` más reciente. Lee con
  `FileShare.ReadWrite|Delete` (el juego mantiene el archivo abierto), muestra las últimas 64 KB al
  entrar y añade lo nuevo cada 800 ms si *Seguir* está marcado. `ERROR`/AV en rojo, `WARN` en
  naranja, `loaded` en verde y las cabeceras en azul; un log de más de 500 000 caracteres se recarga
  desde la cola.
- **Resumen:** versión, `fingerprint`, `hooks`, `plugins`, nombres cargados y conteo de
  errores/avisos. Si el archivo es muy grande, se escanea cabeza + cola y se marca «(parcial)».
- **Refrescar:** reinstala la lista y recarga el log.

## 9. Almacén de proyectos

`%LOCALAPPDATA%\GTABridge\Studio\projects.json`:

```json
{
  "settings": {
    "defaultGameFolder": "C:\\Program Files (x86)\\Grand Theft Auto Vice City",
    "editor": "auto",
    "editorPath": "",
    "showConsole": false,
    "lastKnownVersions": ["1.0.1", "1.0.0"]
  },
  "projects": [
    {
      "name": "MiPlugin",
      "csproj": "C:\\Users\\yo\\Documents\\GTABridge\\MiPlugin\\MiPlugin.csproj",
      "addedUtc": "2026-12-05T17:26:16Z",
      "lastBuildUtc": "2026-12-05T17:28:25Z"
    }
  ]
}
```

- La **carpeta del juego** se lee del `local.props` del proyecto (es la fuente de verdad); el campo
  guardado solo es respaldo para proyectos sin `local.props`.
- Si el JSON está corrupto, se renombra a `projects.json.bad` y se empieza de cero avisando.
- «Añadir existente» acepta un `.csproj` o una carpeta; no escanea el disco en segundo plano.

## 10. Integración en el repositorio

- **CI** (`.github/workflows/ci.yml`): pasos nuevos con el SDK 8 que ya usa el job:
  ```
  dotnet build tools\Studio\GTABridge.Studio\GTABridge.Studio.csproj -c Release -warnaserror
  dotnet test  tools\Studio\GTABridge.Studio.Tests\GTABridge.Studio.Tests.csproj -c Release
  .\pack-studio.ps1

  dotnet build tools\Designer\GTABridge.Designer\GTABridge.Designer.csproj -c Release -warnaserror
  dotnet test  tools\Designer\GTABridge.Designer.Tests\GTABridge.Designer.Tests.csproj -c Release
  .\pack-designer.ps1
  ```
  y sube `artifacts/GTABridge.Studio-*.zip` (`studio`) y `artifacts/GTABridge.Designer-*.zip`
  (`designer`) como artifacts.
- **`pack-studio.ps1`**: publica en `artifacts\studio-<ver>` (framework-dependent, `win-x64`),
  anade README/LICENSE y comprime `artifacts\GTABridge.Studio-<ver>.zip`. `-Version` opcional (por
  defecto la del `.csproj`); `-Release` crea el tag `studio-v<ver>` y `-Publish` lo sube y crea la
  release de GitHub para cambios que no van con una release del SDK.
- **`pack-designer.ps1`**: publica en `artifacts\designer-<ver>` (net48, x86), quita los símbolos,
  comprueba la cabecera PE (`0x014C`) y comprime `artifacts\GTABridge.Designer-<ver>.zip`. La versión
  también sale del `.csproj` del diseñador.
- **`release.ps1`**: construye Studio con `pack-studio.ps1`, el diseñador con `pack-designer.ps1` y
  añade siempre los dos zips a los assets de la release del SDK. Se actualizan sin obligar a subir el
  SDK.
- **Documentación**: este documento; `README` y `#/quickstart` con un aviso de 3 líneas («¿prefieres
  no usar la terminal? Studio está en el release»); `AGENTS.md` (mapa e índice) y `TASKS.md` al día.
- La CLI y `dev.ps1` **siguen siendo el camino documentado**; Studio es un atajo opcional.

## 11. Tests de `Core` (sin juego ni red)

| Caso | Qué comprueba |
|---|---|
| Índice NuGet | Parseo de `versions`, orden descendente y anotación de `1.0.0`. |
| Parcheo del `.csproj` | `1.*` → `1.0.1` con BOM y CRLF; ya fijada; sin `PackageReference` → error claro. |
| `local.props` | XML válido, escape de `&`, ruta con espacios. |
| Validación del juego | Falta `gta-vc.exe`; tamaño distinto; carpeta no escribible (temporales). |
| Almacén | Ida y vuelta, JSON corrupto → respaldo y valores por defecto. |
| Proyecto | Lectura de `AssemblyName` y versión fijada; proyecto movido/ausente. |
| Argumentos | Construcción exacta de los comandos `dotnet new/install/build/list`. |
| Estado pendiente | Serialización y reanudación tras elevar. |
| Runner | Captura de stdout/stderr y código de salida (con un proceso inocuo). |

## 12. P0 — checklist y criterios

- [x] **S0.1** Esqueleto: los tres proyectos compilan, `Core` sin dependencias de UI, tests verdes
  con un caso trivial.
- [x] **S0.2** Catálogo de versiones + tests (incluida la anotación de 1.0.0).
- [x] **S0.3** Parcheo del `.csproj` + `local.props` + tests.
- [x] **S0.4** Runner de `dotnet` con streaming, cancelación y tests.
- [x] **S0.5** `GameInstall`: localizar el exe, normalizar la carpeta de plugins, permisos, proceso y
  lanzamiento con `GTABRIDGE_CONSOLE=0` + tests.
- [x] **S0.6** Almacén de proyectos + tests.
- [x] **S0.7** Orquestación de creación (instalar plantilla, `dotnet new`, parchear, `local.props`,
  build, verificación de versión) con runner falso + tests.
- [x] **S0.8** Ventana principal: lista, botones y panel de salida.
- [x] **S0.9** Asistente + reanudación tras elevar.
- [x] **S0.10** Compilar/desplegar/jugar desde la lista, con cierre del juego y chequeo de caché.
- [x] **S0.11** Ajustes y lanzador de editor (VS Code, Visual Studio 2022/2026, Zed, otro o
  Explorador) con ruta configurable al `.exe` y detección automática.
- [x] **S0.12** `pack-studio.ps1`, CI y asset del release. Primera pasada remota verde (run
  `47577504123`).
- [x] **S0.13** Prueba en partida y documentación al día (`README`, `#/quickstart`, `AGENTS.md`,
  `TASKS.md`, `CHANGELOG`).

**Criterio de cierre de P0:**

1. [x] En una máquina sin `GTABridge\`, sin `GTABridgeLoader.asi`, sin `EasyHook*.dll`, con la
   plantilla desinstalada y la caché de NuGet vacía (`NUGET_PACKAGES` a una carpeta nueva), Studio
   crea `MiPlugin` para VC con la versión **1.0.1**, lo despliega y arranca el juego (25,9 s).
2. [x] En partida: `version 1.0.1 | fingerprint: exact | hooks: 11`, `loaded Demo`/`MiPlugin`, HUD
   visible, ped con M4 y blip, y `MissionScope('Demo') cerrado: 2 entidades, 1 modelos`, sin AV.
3. [x] Al reabrir Studio, el proyecto sigue en la lista y *Compilar*, *Desplegar* y *Jugar* funcionan.
4. [x] La creación por CLI (los comandos del tutorial) sigue funcionando igual.
5. [x] Tests y CI verdes; sin AV ni excepciones no controladas. **Local:** 118/118 (97 en P0) y
   `-warnaserror` verdes. **Remoto:** P0 run `47577504123`, P1 run `47582504934` y 0.2.1 run
   `47584302861`, en verde.

La ruta del editor se verificó con un `.exe` falso configurado como «Otro»: Ajustes guardó
`editorPath`, *Abrir en el editor* lanzó ese ejecutable con la carpeta del proyecto y *Detectar*
encuentra en esta máquina Zed (`%LOCALAPPDATA%\Programs\Zed\Zed.exe`) y Visual Studio 2026
(`...\Microsoft Visual Studio\18\Community\Common7\IDE\devenv.exe`, vía `vswhere -prerelease` o el
fallback por carpetas).

## 13. P1 (implementado) y P2

**P1** - cerrado el 2026-12-05 en la GUI con un proyecto temporal, 118 tests y CI verde (run
`47582504934`).

- **Pestaña «Juego»** (`GameTabControl`, `DeployedPlugins`): lista los `*.net.dll` y sus
  `.disabled`, permite activar/desactivar sin borrar y abre la carpeta de logs. Verificado
  `test.net.dll` → `test.net.dll.disabled` → `test.net.dll`.
- **Tail del log** (`GameLogs`, `GameLogLines`): lectura compartida, *Seguir*, resaltado de
  `ERROR`/AV/`WARN`/cabeceras/`loaded` y resumen de la última partida. Verificado con una línea
  `ERROR ... 0xC0000005` añadida al log: aparece en rojo y el resumen pasa a `errores: 1`.
- **Dev loop** (`DevLoop`): abre `dev.ps1` en una consola real con `-NoExit` (Ctrl+C funciona). Si el
  juego está abierto, avisa antes porque `dev.ps1` lo cierra sin preguntar. Verificado con un
  `dev.ps1` que escribió su marcador.
- **Cambiar versión** (`VersionChangeOrchestrator`, `ChangeVersionForm`): catálogo + manual, parcheo
  con BOM/CRLF, `restore`, verificación con `dotnet list package` y **rollback** exacto si falla.
  Verificado en la GUI `1.0.1 -> 1.* -> 1.0.1` con restore real.

**P2** - cerrado el 2026-12-06. La 0.3.0 (137 tests) salió en el release `v1.0.1`; la **0.3.1**
(141 tests) convierte la galería en esqueletos mínimos y hace que *Vacío* escriba su propio
`Plugin.cs`, y viaja en el release `v1.0.5`. La **0.4.0** (146 tests) añade la base
`Plugin`/`Script` para *Vacío* (y `--base` en el modo headless). El release del SDK es el único
canal: no hay tag `studio-v*` propio.

- **Página web `/studio/`** con capturas reales de la ventana en claro y oscuro, requisitos, flujo,
  galería y límites (sección `studio` de `docs/web/content/`).
- **Comprobar actualizaciones**: el botón *Actualizaciones* consulta la última versión publicada de
  `GTABridge.VC` con el mismo `PackageVersionCatalog` que usa *Cambiar versión* (nuget.org + caché),
  la compara con las versiones fijadas de los proyectos (`PackageVersions.IsNewer`) y ofrece abrir
  la página del paquete. Al arrancar se comprueba en segundo plano y solo se anuncia en la barra.
- **Galería de ejemplos**: el asistente añade un combo *Ejemplo* (vacío, misión, vehículo, HUD) y
  **la 0.4.0** un combo *Base del plugin* para *Vacío*. `Samples.Write` reescribe **solo**
  `Plugin.cs`; las cuatro opciones escriben un fichero distinto y corto. *Vacío* puede ser un
  `Plugin` con `OnTick`/`OnDraw`/`Shutdown` vacíos o un `Script` con `Main` y `Wait.Frames(1)`
  (no hereda la demo de la plantilla publicada), *misión* es un `Script` con `Main` y
  `Wait.Until`, *vehículo* crea un Infernus con `Streaming.LoadModel` + `MissionScope` y *HUD*
  pinta un contador con `Text.Print`. Todos compilan contra el SDK sin dependencias extra. El modo
  headless lleva `SampleId` y `--base plugin|script`, y la reanudación conserva ambos.
- **Tema claro/oscuro**: `ThemeManager` pinta ventana, paneles, cajas, botones, pestañas y listas
  (cabecera y filas incluidas) y pide a DWM la barra de título oscura. La vista previa se aplica en
  el propio diálogo de Ajustes; cancelar restaura el tema guardado. Las barras de desplazamiento
  nativas siguen el tema de Windows y no se repintan.
- **Idioma castellano/inglés**: los textos viven en `Localization` (claves con par ES/EN) y
  `Strings` los expone como propiedades, así que al cambiar el idioma se reconstruye la ventana sin
  reiniciar. Los diálogos nuevos ya salen en el idioma activo.
- **Persistencia**: `StudioSettings.Theme` y `StudioSettings.Language` viajan en
  `%LOCALAPPDATA%\GTABridge\Studio\projects.json`; `Normalize` corrige valores inválidos y un JSON
  antiguo sin esos campos arranca en claro/español. Cubierto por tests.

## 14. Riesgos asumidos

- **SmartScreen** por no estar firmado: se documenta.
- **`dotnet new install` toca el hive global** de plantillas del usuario: Studio lo avisa y no
  desinstala nada por su cuenta.
- **`net8.0-windows` está fuera de soporte** desde noviembre de 2026; `RollForward=LatestMajor` lo
  ejecuta sobre el runtime instalado (11 en la máquina de pruebas). Subir a `net10.0-windows` es una
  línea cuando se decida.
- **Activar/desactivar con el juego abierto:** el DLL puede estar bloqueado; Studio pregunta y lo
  cierra antes de renombrar. No lo relanza: el cambio se aplica al arrancarlo de nuevo.
- **El tail no bloquea el log:** abre con `FileShare.ReadWrite|Delete` y relee desde un offset; si
  el archivo se trunca o rota, recarga. Un log enorme se recorta en la vista (500 000 caracteres) y
  el resumen se marca «(parcial)» si solo se escanea cabeza + cola.
- **`dev.ps1` cierra el juego sin preguntar** al guardar un cambio (no hay hot-reload real). Studio
  avisa solo si el juego está abierto; guarda la partida antes.
- **Cambiar versión** necesita `restore` (red o caché). Si falla el restore o la versión resuelta no
  coincide tras limpiar la caché HTTP, el `.csproj` se restaura byte a byte.
- **Tema oscuro parcial por diseño:** se pintan los controles propios; las barras de desplazamiento,
  los menús de sistema y los diálogos nativos siguen el tema de Windows. La barra de título se pide
  a DWM y, si el sistema no la acepta, se queda clara sin romper nada.
- **Idioma:** cambiar de idioma reconstruye los controles de la ventana principal (se conserva el
  estado y la selección); una ventana abierta en otro idioma no se traduce en caliente.
- **Alcance**: cualquier función que no esté en §12/§13 queda para una fase posterior.

## 15. Cómo lo verifica un agente

```powershell
dotnet build tools\Studio\GTABridge.Studio\GTABridge.Studio.csproj -c Release -warnaserror
dotnet test  tools\Studio\GTABridge.Studio.Tests\GTABridge.Studio.Tests.csproj -c Release
.\pack-studio.ps1
```

P1 se verifica en la GUI con un proyecto temporal cuyo `local.props` apunte a una carpeta de juego
con plugins y logs:

1. Abrir la pestaña **Juego** y comprobar la lista de `*.net.dll` y el resumen (`version`,
   `fingerprint`, `hooks`, `plugins`, cargados).
2. Seleccionar un plugin, *Desactivar* (debe aparecer `X.net.dll.disabled` y la fila en gris) y
   *Activar* (vuelve el nombre original).
3. Añadir una línea `ERROR ... 0xC0000005` al log más reciente: con *Seguir* marcado debe aparecer
   en rojo y el resumen debe subir `errores`.
4. Pulsar *Dev loop* con un `dev.ps1` que escriba un marcador; comprobar que se abre la consola y
   que Ctrl+C la corta.
5. *Cambiar versión* `1.0.1 -> 1.* -> 1.0.1`: comprobar el `.csproj`, la versión resuelta en la
   salida y que un fallo de restore revierte (tests de `VersionChangeOrchestrator`).
6. *Añadir existente* → *Proyecto (*.csproj)...*: elegir un `.csproj` real y comprobar que el
   diálogo se abre, la fila aparece y no salta `ObjectDisposedException` (la regresión de la 0.2.0;
   reproducida con clic/`InvokePattern` sobre el menú en el runtime 11.0.0).

Prueba en partida de P0 (la misma de la segunda pasada del junior, pero con clics): borrar los
artefactos del SDK del juego, desinstalar la plantilla, vaciar la caché HTTP y crear el plugin desde
Studio. Evidencia esperada en `<juego>\GTABridge\logs\`:

```text
[GTABridge] version 1.0.1 | fingerprint: exact
[GTABridge] ... hooks: 11 | plugins: N
[GTABridge]   loaded MiPlugin
```

El mismo camino se puede recorrer sin clics (para CI o una comprobación rápida). Escribe un log con
líneas `RESULT` y devuelve 0 si funciona:

```powershell
GTABridge.Studio.exe --create-headless --name MiPlugin --author Tester `
  --parent "$env:USERPROFILE\Documents\GTABridge" `
  --game "C:\Program Files (x86)\Grand Theft Auto Vice City" `
  --version 1.0.1 --log "$env:TEMP\studio.log"
```

Si algo falla, se anota en `TASKS.md` con el log y el comando exacto; no se marca S0.x como hecho sin
esa evidencia (regla 12 de `AGENTS.md`).


## 16. Actualizaci?n 0.4.1 (2026-12-16)

- **?ltima disponible:** `PackageVersionCatalog` combina nuget.org con los `.nupkg` de
  `Documents\GTABridge\artifacts` (o `GTABRIDGE_ARTIFACTS`). Al crear con *?ltima (1.*)* se instala
  la plantilla local m?s reciente con `dotnet new install GTABridge.VC.Templates::<ver> --nuget-source <artifacts>`
  y el `.csproj` a?ade esa carpeta como fuente (`--Artifacts`) cuando no es el `..\artifacts` hermano,
  as? que cualquier carpeta padre restaura `GTABridge.VC 1.6.0`. Sin red se listan las versiones locales.
- **UiKit:** si existe `UiKit\UiKit.csproj` junto a la carpeta padre (o en `Documents\GTABridge\UiKit`),
  el proyecto creado lo referencia; `dotnet build` deja el `UiKit.dll` m?s reciente en la salida del
  proyecto (caja de herramientas y vista previa del dise?ador) y `Deploy` lo copia al juego.
- **Designer en proyectos nuevos:** si el proyecto no tiene `*.Designer.cs`, *Dise?ar* ofrece crear
  `MainForm` y lanza `GTABridge.Designer.exe --project <csproj> --new-form MainForm`. La b?squeda del
  ejecutable tambi?n mira carpetas hermanas `GTABridge.Designer-<versi?n>` (la disposici?n de
  `Documents\GTABridge-Setup`), eligiendo la de mayor versi?n.
- **Verificaci?n:** 171/171 tests de Studio y 181/181 del Designer; proyecto creado con
  `--create-headless` fuera de `Documents\GTABridge`, `GTABridge.VC 1.6.0` resuelto, `UiKit 0.9.5` en
  `bin\Debug`, `MainForm.cs`/`MainForm.Designer.cs` creados por Designer 0.2.6 y compilaci?n sin errores.

## 17. Actualizaci?n 0.4.2 (2026-12-16)

- **Bot?n DevConsole:** la barra de herramientas y la pesta?a Juego abren el visor externo para
  el juego seleccionado o en ejecuci?n (`--pid` si el juego est? abierto). Studio busca
  `GTABridge.DevConsole.exe` en `<juego>\GTABridge\DevConsole\`, junto a Studio, en `DevConsole\`,
  en una carpeta hermana `GTABridge.DevConsole-<versi?n>`, en el build del repositorio y en el
  `PATH`; si falta, muestra una pista clara para descomprimir `GTABridge.DevConsole-<versi?n>.zip`.
- **Pruebas:** 181/181 tests de Studio (9 nuevos `DevConsoleLauncherTests`); build Release
  `-warnaserror` limpio.
- **Visor:** DevConsole 0.2.0 verificado en partida con grabaci?n/reproducci?n y exportaci?n
  (`gtabridge-2026-12-16_230701.log`); sin cambios de API del SDK.

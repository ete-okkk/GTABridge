# Publicación — lista de tareas

> Estado: **2026-12-07. 1.0.5 publicada; releases y tags anteriores retirados de GitHub.** La
> `v1.0.5` pasa los comentarios y el XML/IntelliSense del código a inglés, regenera los 637 wrappers
> con las descripciones inglesas, mantiene la web bilingüe (`/` español, `/en/` inglés) con la
> referencia API española en `docs/web/i18n/api.es.json` y corrige el parpadeo de maquetación de las
> páginas estáticas. Sin cambios de API. Lleva Studio 0.4.0, el loader, el zip y los dos `.nupkg`.
> Solo queda subir los `.nupkg` 1.0.5 a nuget.org; los 1.0.2 siguen en NuGet y **hay que
> deslistarlos** (la 1.0.0 está deslistada). Quedan también el Discord y la reserva del prefijo
> `GTABridge.*`.

## Decisiones tomadas

- **Versión 1.0.0.** Es la primera publicación con los IDs `GTABridge.*`; 1.2.0/1.3.0 fueron
  internas antes del renombre. Una versión de NuGet no se puede borrar, solo deslistar.
- **Repositorio público** (decisión 2026-12-05). El código se publica con licencia MIT, como el
  proyecto original, para que la gente lo encuentre, lo use y le dé estrellas. Se activan GitHub
  Pages, Issues y Discussions; el proyecto sigue **cerrado a contribuciones** (sin PRs).
- **El loader viaja en el paquete.** `GTABridge.VC` incluye `GTABridgeLoader.asi` y `Deploy` lo
  copia junto a `gta-vc.exe`. El GitHub Release con el zip es una comodidad, no un requisito.
- **Sin `nuget.config` en la plantilla.** Dentro del repo usa `artifacts\` si existe; fuera
  restaura de nuget.org.

## Por qué público

- GitHub Pages da una URL estable para la documentación y la referencia API
  (`https://ete-okkk.github.io/GTABridge/`), sin hosting aparte.
- Issues y Discussions dan un canal de bugs y dudas indexable, además del Discord.
- El repo es la carta de presentación: README, banner, topics, licencia y releases.
- Las estrellas y el tráfico de GitHub son la métrica de alcance que no da NuGet.

## Fase A — Abrir el repositorio (antes de publicar nada)

### A.1 Verificación de seguridad (ya hecha, repetir si hay cambios)

- [x] Sin `local.props`, logs, dumps, `artifacts/`, `packages/`, `.nupkg`, `.zip` ni `crash-*` en
      **todo** el historial (`git log --all --name-only`).
- [x] Sin tokens, API keys ni contraseñas en el árbol actual.
- [x] `.gitignore` cubre `local.props`, `*.log`, `artifacts/`, `packages/`, dumps y crashes.
- [x] Revisar `git status` y que el último commit es el que quieres enseñar.
- [x] Decidir qué hacer con `C:\Users\ete` embebido en el PDB del loader precompilado: solo revela
      el nombre de usuario, que ya está en el handle `ete-okkk`; no es un secreto.

### A.2 Cambiar la visibilidad

1. GitHub → repo → **Settings → General → Danger Zone → Change visibility → Public**.
2. Confirmar el nombre: `ete-okkk/GTABridge`.
3. En **About** (engranaje de la portada):
   - **Description:** `A .NET SDK and runtime bridge for Grand Theft Auto: write plugins and mods in C# with the game's real classes. GTA Vice City 1.0 EN.`
   - **Website:** `https://ete-okkk.github.io/GTABridge/` (se rellena cuando Pages esté activo).
   - **Topics:** `gta`, `gta-vice-city`, `vice-city`, `modding`, `csharp`, `dotnet`,
     `net-framework`, `plugin-sdk`, `sdk`, `game-modding`, `asi`.
   - **Social preview:** subir `assets/banner.png` (Settings → General → Social preview).
4. Comprobar que GitHub detecta la licencia MIT en la portada.

### A.3 Issues, Discussions y seguridad

- [x] **Issues:** activadas (Settings → General → Features → Issues).
- [x] **Discussions:** activadas (Settings → General → Features → Discussions). Categorías
      mínimas: *Q&A*, *Show and tell*, *Ideas*.
- [x] **Plantilla de bug:** ya está en `.github/ISSUE_TEMPLATE/bug_report.yml`; comprobar que
      aparece al pulsar *New issue*.
- [ ] **Private vulnerability reporting:** activarlo si se quiere canal privado para fallos de
      seguridad (Settings → Code security).

## Fase B — GitHub Pages

El workflow ya existe (`.github/workflows/pages.yml`) y se salta solo mientras el repo es privado.

1. **Settings → Pages → Build and deployment → Source: GitHub Actions.**
   (El workflow también intenta habilitarlo con `enablement: true`.)
2. Lanzar el workflow: **Actions → Pages → Run workflow** (o hacer cualquier push a `master`).
3. Esperar al job `deploy` y comprobar:
   - `https://ete-okkk.github.io/GTABridge/`
   - la referencia API carga (`#/api`) y el buscador funciona.

- [x] Pages activo y URL accesible sin login.
- [x] `docs/web` se regenera en CI (la API no se commitea).

## Fase C — Publicar los paquetes en NuGet

Orden obligatorio: primero el SDK, después la plantilla.

**Web (recomendado para el estreno):**

1. `https://www.nuget.org/packages/manage/upload`.
2. Subir `artifacts\GTABridge.VC.1.0.0.nupkg`, revisar metadatos y publicar.
3. Subir `artifacts\GTABridge.VC.Templates.1.0.0.nupkg` y publicar.

**CLI con API key** (Account → API Keys → *Push new packages and package versions*,
glob `GTABridge.*`):

```powershell
dotnet nuget push artifacts\GTABridge.VC.1.0.0.nupkg `
  --api-key <KEY> --source https://api.nuget.org/v3/index.json
dotnet nuget push artifacts\GTABridge.VC.Templates.1.0.0.nupkg `
  --api-key <KEY> --source https://api.nuget.org/v3/index.json
```

- [x] `GTABridge.VC` 1.0.0 publicado.
- [x] `GTABridge.VC.Templates` 1.0.0 publicado.
- [x] La página del paquete muestra el README, el icono y la licencia MIT.

## Fase D — GitHub Release

> Ya existe un tag `1.0` de 2020 del proyecto original. El nuevo es **`v1.0.0`**.

**Composición obligatoria de cada release del SDK:**

| Asset | Contenido |
|---|---|
| `GTABridge.VC-<versión>.zip` | `GTABridgeLoader.asi` en la raíz y la carpeta `GTABridge\` con el runtime completo (`GTABridge.dll`, EasyHook, `System.*`, README y licencias). **Cero mods de fábrica.** |
| `GTABridgeLoader.asi` | El loader suelto, para quien ya tiene la carpeta instalada. |
| `GTABridge.Studio-<versión>.zip` | GTABridge Studio en la versión más reciente del `.csproj`. |
| `GTABridge.Designer-<versión>.zip` | GTABridge Designer (x86, net48) en la versión más reciente de su `.csproj`. |
| `GTABridge.VC.<versión>.nupkg` | El paquete NuGet del SDK. |
| `GTABridge.VC.Templates.<versión>.nupkg` | La plantilla `dotnet new`. |

`release.ps1` construye y adjunta los seis. No se sube `GTABridge.Smoke.net.dll` ni ningún proyecto
de prueba de la raíz.

**Automático (con `gh` autenticado):**

```powershell
.\release.ps1 -Version 1.0.1 -Update -Publish -Branch "ete-okkk/SDK"
```

`-Update` no crea tags: reconstruye los artefactos y reemplaza los assets del release existente con
`gh release upload --clobber`. Para una versión nueva, usa `-Version X.Y.Z -Tag -Publish`.

**Manual:** crear el release en GitHub con:
- Tag: `v<versión>` (target `master`).
- Título: `GTABridge <versión>`.
- Adjuntos: los cinco assets de la tabla anterior.
- Notas: qué incluye el zip, loader incluido, Studio, enlace a NuGet y a Pages.

- [x] Releases `v1.0.0` y `v1.0.1` publicados y **retirados** el 2026-12-06; solo queda `v1.0.5`.
- [x] Release `v1.0.2` publicado con la plantilla mínima y Studio 0.3.1.
- [x] `GTABridge.VC.1.0.2.nupkg` y `GTABridge.VC.Templates.1.0.2.nupkg` subidos a nuget.org.
- [x] **1.0.3** verificada en partida (`gtabridge-2026-12-06_202926.log`); su release y tag se
      **retiraron** el 2026-12-06. Los paquetes 1.0.3 siguen en nuget.org.
- [x] **1.0.4** verificada en partida (`gtabridge-2026-12-06_225648.log`) y release `v1.0.4`
      **publicado** con Studio 0.4.0, el loader, el zip y los dos `.nupkg` (187/187 tests).
- [x] **1.0.5** publicada con la web bilingüe y el arreglo de maquetación (187/187 + 146/146 tests);
      release `v1.0.5` **publicado** con Studio 0.4.0, el loader, el zip y los dos `.nupkg`.
- [x] Releases/tags `1.0`, `v1.0.0`, `v1.0.1`, `v1.0.3` y `v1.0.4` retirados; solo queda `v1.0.5`.
- [ ] Subir `GTABridge.VC.1.0.5.nupkg` y `GTABridge.VC.Templates.1.0.5.nupkg` a nuget.org.
- [x] Release `v1.0.2` **retirada** (release y tag eliminados): su fallo de reinicio la hacía
      inservible frente a la 1.0.3. Los paquetes 1.0.2 de nuget.org hay que **deslistarlos**.
- [x] `GTABridge.VC.1.0.3.nupkg` y `GTABridge.VC.Templates.1.0.3.nupkg` subidos a nuget.org.
- [ ] Deslistar `GTABridge.VC` 1.0.2 y `GTABridge.VC.Templates` 1.0.2
      (`comando de la Fase C`, cambiando la versión).
- [x] El zip descarga y contiene `GTABridgeLoader.asi` y la carpeta `GTABridge\`, sin `.net.dll`.

## Fase E — Verificar desde una máquina limpia

Sin `--Artifacts`, sin `nuget.config` y con `NUGET_PACKAGES` vacío:

```powershell
$env:NUGET_PACKAGES = "$env:TEMP\gtabridge-clean\packages"
dotnet new uninstall GTABridge.VC.Templates
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod --Author "Tu nombre"
cd MiMod
dotnet restore
dotnet build
```

- [x] Restaura `GTABridge.VC 1.0.0` de nuget.org (sin `NU1101`/`NU1301`).
- [x] `dotnet build` compila sin errores.
- [x] `dotnet build -t:Deploy` con un `gta-vc.exe` de prueba deja `GTABridgeLoader.asi` a su lado
      y el runtime en `GTABridge\`.
- [ ] En partida: log `[GTABridge] ... version 1.0.0`, `loaded MiMod`, **G** crea el vehículo.
- [ ] `GTABRIDGE_SMOKE=1`: `SMOKE OK` en `GTABridge\logs\gtabridge-<fecha>.log`.

## Fase F — Después de la primera publicación

- [ ] Pedir la **reserva de prefijo `GTABridge.*`** en nuget.org (Account → Package ID prefix
      reservation) para proteger `GTABridge.III`, `GTABridge.SA`, etc.
- [ ] Crear el **Discord propio** y enlazarlo en el README del repo, el del paquete y la web.
      El Discord viejo de GTASDK.NET no es soporte oficial.
- [ ] **Prueba del junior** desde el paquete público: una persona nueva escribe el script de 30
      líneas en **< 15 minutos** usando solo la documentación publicada. Es el criterio de cierre
      de la Fase 4.
- [ ] Anotar la evidencia (fecha, versión, resultado) en `TASKS.md` §6.2 y actualizar `PLAN.md`.
- [ ] Revisar el tráfico y las estrellas; el repo público ya se puede compartir en foros/Discord.

## Incidente 1.0.0 → 1.0.1

La prueba del junior en una instalación limpia encontró esto:

- El juego arrancaba con `GTABridge 1.0.0` y `loaded MiMod`, pero con `hooks: 0` y
  `FileNotFoundException` de `EasyHook` (y luego de `System.*`).
- La causa: el loader carga `GTABridge.dll` con `Assembly.LoadFrom` desde `<juego>\GTABridge\`, y
  el CLR no añadía esa carpeta al *probing path*. En una instalación nueva, sin una copia previa de
  `EasyHook.dll` junto a `gta-vc.exe`, las dependencias no se encontraban.
- Se confirmó copiando `EasyHook.dll` a la raíz del juego: `hooks: 11` y el Infernus se creó.
- **Arreglo:** `Main.Init` registra un `AssemblyResolve` que resuelve las dependencias desde la
  carpeta de `GTABridge.dll`, antes de `Diagnostics` y `GameEvents`. Verificado sin EasyHook en la
  raíz: `hooks: 11`, `loaded MiMod` y vehículo creado.
- **Publicación:** 1.0.1. La 1.0.0 se deslista; no se puede borrar.

Lección: la prueba tiene que hacerse **sin** una instalación previa del SDK en el juego. Una copia
vieja de EasyHook en la raíz ocultaba el fallo.

## Cómo deslistar una versión (procedimiento)

El lápiz de **Manage Packages** (`https://www.nuget.org/account/Packages`) abre la página *Edit* de
una versión concreta, no un menú con «Unlist». El deslistado es una **casilla que hay que
desmarcar** y guardar:

1. Abre la versión exacta:
   `https://www.nuget.org/packages/<ID>/<versión>/Edit`.
2. Desmarca **«List \<ID\> in search results»** y pulsa **Save**.
3. Comprueba que la página pública de esa versión muestra el aviso *This package is unlisted* y que
   el API lo refleja: `https://api.nuget.org/v3/registration5-gz-semver2/<id>/<versión>.json` →
   `"listed": false`.

Notas:

- La tabla de Manage Packages muestra como *Latest Version* la última versión **indexada**, no la
  que se acaba de subir: una versión recién subida puede tardar unos minutos en indexarse y en
  aparecer ahí (la propia página del paquete lo dice: *This package has not been indexed yet*).
- Deslistar no rompe a quien ya depende de esa versión: se sigue pudiendo restaurar por número
  exacto. Lo que se evita es que sea la que elige `1.*`.
- **No deslistes la última versión publicada** hasta que la nueva esté indexada, o `dotnet new
  install <plantilla>` se queda sin nada que ofrecer.

## Después de publicar un patch

`dotnet restore` puede seguir resolviendo la versión **anterior** aunque la nueva ya esté indexada:
la lista de versiones del feed se guarda en la caché HTTP de NuGet. Pasó al publicar la 1.0.1 (un
restore en limpio eligió 1.0.0 hasta vaciar la caché). No es un fallo del paquete:

```powershell
dotnet nuget locals http-cache --clear
dotnet restore --force-evaluate
```

En una máquina nueva no hay caché y `1.*` resuelve la última versión al momento. Para comprobar qué
versión hay publicada sin depender de la caché:

```powershell
(Invoke-RestMethod https://api.nuget.org/v3-flatcontainer/gtabridge.vc/index.json).versions
```

## Carpetas locales de entrega

Fuera del repositorio se guardan siempre las últimas builds, para no tener que buscarlas en
`artifacts\` ni en un release antiguo (regla desde el 2026-12-11, ver `AGENTS.md`):

- `C:\Users\ete\Documents\GTABridge-Setup\` (hermana de `GTABridge\`, nunca dentro): los
  `GTABridge.Studio-<ver>.zip` y `GTABridge.Designer-<ver>.zip`, solo la versión actual, con un
  `README.txt` que las lista.
- `C:\Users\ete\Documents\GTABridge\artifacts\`: `GTABridge.VC.<ver>.nupkg` y
  `GTABridge.VC.Templates.<ver>.nupkg`, solo la versión actual.

Se copian desde `artifacts\` del repositorio después de `pack-studio.ps1`, `pack-designer.ps1` o
`pack.ps1`, comprobando antes la versión del exe dentro del zip y el SHA-256 de los `.nupkg`.

## Si algo sale mal

- NuGet **no permite borrar** una versión: se **deslista** (ver el procedimiento de arriba) y se
  publica un patch.
- Si el fallo es del paquete y aún no se ha publicado la plantilla, basta con no subirla y corregir
  el SDK.
- Si el fallo es solo del loader, se publica un patch sin tocar la API; los mods existentes siguen
  compilando porque el `PackageReference` es flotante (`1.*`).
- Si Pages falla, el artifact `api-site` de CI sigue teniendo la web descargable.

## Criterio de cierre de la 1.0.0

1. El repo es público, con descripción, topics, licencia y social preview.
2. Pages responde en `https://ete-okkk.github.io/GTABridge/`.
3. Los dos paquetes están en nuget.org y la plantilla instala desde una máquina limpia.
4. El release `v1.0.0` existe y el zip lleva el loader.
5. Un mod creado solo con la documentación publicada compila, despliega y se ve en partida.
6. Hay canal de soporte anunciado (Issues/Discussions + Discord) y la prueba del junior está
   anotada.

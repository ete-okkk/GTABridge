# Publicación 1.0.0 — lista de tareas

> Estado: **2026-12-05**. Código y paquetes cerrados en `9907439` (build Release `-warnaserror`
> 0/0, tests 160/160, `Generated` y catálogo al día). Cuenta de nuget.org con el **correo
> confirmado**. Esta lista es la única fuente de verdad para publicar; `TASKS.md` §9 solo la enlaza.

## Decisiones tomadas

- **Versión 1.0.0.** Es la primera publicación con los IDs `GTABridge.*`; 1.2.0/1.3.0 fueron
  internas antes del renombre. Una versión de NuGet no se puede borrar, solo deslistar.
- **Repositorio privado.** El código no se publica. Sí se publican los paquetes, el README que
  viaja dentro de ellos y, si se decide, la web estática en un hosting externo.
- **El loader viaja en el paquete.** `GTABridge.VC` incluye `GTABridgeLoader.asi` y `Deploy` lo
  copia junto a `gta-vc.exe`. Un usuario no necesita GitHub Releases ni acceso al repo para que un
  mod funcione.
- **Sin `nuget.config` en la plantilla.** Dentro del repo usa `artifacts\` si existe; fuera
  restaura de nuget.org.

## Consecuencias del repo privado (asumidas)

| Área | Efecto | Mitigación |
|---|---|---|
| `RepositoryUrl` / `PackageProjectUrl` | Un usuario que haga clic verá 404. | No bloquea nada; se puede apuntar a la web cuando exista. |
| GitHub Pages | No disponible en un repo privado con plan gratuito. | Web en Cloudflare Pages / Netlify (conectan repo privado) o se omite. |
| Issues / Discussions | No hay canal público de bugs en GitHub. | **Discord propio** como canal oficial; el README del paquete explica cómo reportar. |
| Código fuente | No se puede clonar ni auditar. | Es una decisión del proyecto; la licencia MIT sigue aplicando al código distribuido. |
| Releases de GitHub | No son la vía de instalación. | El zip manual se puede colgar igualmente en un release aunque el repo sea privado (solo lo ve quien tenga acceso). |

Si más adelante se quiere un canal público de issues sin abrir el código, la opción limpia es un
repo **público y vacío de código** (`GTABridge-support` o similar) solo con la web publicada
(Pages) y las plantillas de issue. No es necesario para la 1.0.0.

## 0. Antes de subir (5 minutos)

- [x] Correo de nuget.org confirmado.
- [ ] `git fetch --prune` y `git rev-list --left-right --count HEAD...origin/master` → `0 0`.
- [ ] Árbol limpio: `git status --short` sin salida.
- [ ] `HEAD` es el commit que se publica (hoy `9907439` o el que lo sustituya tras esta lista).
- [ ] Reempaquetar tras cualquier cambio:
      `.\pack.ps1` y comprobar que los `.nuspec` llevan `1.0.0` y el commit actual.

## 1. Publicar los paquetes

Orden obligatorio: primero el SDK, después la plantilla (la plantilla referencia el SDK).

**Web (recomendado para el estreno):**

1. Abrir `https://www.nuget.org/packages/manage/upload`.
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

- [ ] `GTABridge.VC` 1.0.0 publicado.
- [ ] `GTABridge.VC.Templates` 1.0.0 publicado.
- [ ] Esperar a que nuget.org indexe (la página del paquete existe y el README se ve).

## 2. Verificar el paquete publicado (carpeta limpia)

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

- [ ] Restaura `GTABridge.VC 1.0.0` de nuget.org (sin `NU1101`/`NU1301`).
- [ ] `dotnet build` compila sin errores.
- [ ] `dotnet build -t:Deploy` con un `gta-vc.exe` de prueba en la carpeta padre deja
      `GTABridgeLoader.asi` a su lado y el runtime en `GTABridge\`.
- [ ] El paquete descargado contiene `build\native\GTABridgeLoader.asi` (772 KB el `.nupkg`).

## 3. Prueba en partida (puerta real)

- [ ] Copiar el zip de `artifacts\GTABridge.VC-1.0.0.zip` a una instalación de VC 1.0 EN limpia
      (o usar `Deploy`).
- [ ] Arrancar `gta-vc.exe` desde su carpeta; el log muestra `[GTABridge] ... version 1.0.0` y
      `loaded MiMod`.
- [ ] **G** crea el vehículo de la plantilla; cerrar el juego sin AV.
- [ ] `GTABRIDGE_SMOKE=1`: `SMOKE OK` en `GTABridge\logs\gtabridge-<fecha>.log`.

## 4. Documentación y soporte (repo privado)

- [ ] **Canal de bugs:** crear el Discord y poner la invitación en `README.md` (sección Support) y
      en el README del paquete. Mientras no exista, el README no debe prometer Issues de GitHub.
- [ ] **Web (opcional):** desplegar `docs/web/` en Cloudflare Pages o Netlify conectado al repo
      privado. Si no se hace, el onboarding vive en el README del paquete (nuget.org) y en el zip.
- [ ] **Enlaces muertos:** revisar `PackageProjectUrl` y `RepositoryUrl`. Si el repo sigue privado,
      dejar solo la URL que se quiera enseñar; no rompe la instalación.
- [ ] **Aviso de soporte:** dejar claro que el proyecto es cerrado (sin PRs) y que el soporte es
      comunitario por Discord.

## 5. Después de la primera publicación

- [ ] Pedir la **reserva de prefijo `GTABridge.*`** en nuget.org (Account → Package ID prefix
      reservation) para proteger `GTABridge.III`, `GTABridge.SA`, etc.
- [ ] Verificar que `GTABridge.III`, `GTABridge.SA`, `GTABridge.SanAndreas`, `GTABridge.Core` y
      `GTABridge.Templates` siguen libres o quedan cubiertos por la reserva.
- [ ] **Prueba del junior** desde el paquete público: una persona nueva escribe el script de 30
      líneas en **< 15 minutos** usando solo la documentación publicada. Es el criterio de cierre
      de la Fase 4; no se hace desde `artifacts\`.
- [ ] Anotar la evidencia (fecha, versión, resultado) en `TASKS.md` §6.2 y actualizar `PLAN.md`.
- [ ] Zip y notas de release: si se quiere un release manual, adjuntar
      `artifacts\GTABridge.VC-1.0.0.zip`; no es necesario para que NuGet funcione.

## 6. Si algo sale mal

- NuGet **no permite borrar** una versión: se **deslista** (Manage → Unlist) y se publica 1.0.1.
- Si el fallo es del paquete y aún no se ha publicado la plantilla, basta con no subir la plantilla
  y corregir el SDK.
- Si el fallo es solo del loader, se puede publicar 1.0.1 sin tocar la API; los mods existentes
  siguen compilando porque el `PackageReference` es flotante (`1.*`).

## Criterio de cierre de la 1.0.0

1. Los dos paquetes están en nuget.org y `dotnet new install GTABridge.VC.Templates` funciona
   desde una máquina limpia.
2. Un mod creado solo con la documentación publicada compila, despliega y se ve en partida.
3. El loader se copia solo con `Deploy`; nadie tiene que descargar nada aparte.
4. Hay un canal de soporte anunciado (Discord) y el README del paquete no apunta a enlaces muertos.
5. La prueba del junior se ha hecho y está anotada.

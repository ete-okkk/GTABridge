# Compilar y desplegar GTABridge

> **Alcance:** GTA Vice City **1.0 EN**, .NET Framework **4.8**, **x86**.
> Esta página es para quien va a tocar el SDK o las herramientas internas, no para instalar el mod
> (eso está en el README).

---

## 1. Requisitos

| | |
|---|---|
| .NET SDK | 6.0 o superior (probado con 11.0). Trae `dotnet build` y el MSBuild que necesitamos. |
| Target pack | .NET Framework **4.8** (lo instala Visual Studio; también sirve el *Developer Pack*). |
| Windows | Obligatorio: `net48` solo compila en Windows. |
| Para el loader | MSBuild de Visual Studio (el proyecto es C++/CLI, ver §6). |

Comprobar:

```powershell
dotnet --version
```

Si `dotnet` no existe, instala el **.NET SDK** desde <https://dotnet.microsoft.com/download>.

---

## 2. Compilar (3 comandos)

```powershell
dotnet build GTABridge.Managed.slnf              # SDK + los 5 mods + tests + smoke, Debug
dotnet build GTABridge.Managed.slnf -c Release   # Release
dotnet build GTABridge.Managed.slnf -t:Deploy    # compila y copia a la carpeta del juego
```

`GTABridge.Managed.slnf` es una **filtro de solución**: la solución real (`GTABridge.sln`) sin el
proyecto C++/CLI, que no lo entiende el SDK de .NET. El SDK y los cinco mods salen en
`<proyecto>\bin\<Configuración>\`.

> `dotnet build GTABridge.sln` también funciona (la configuración `Any CPU` no selecciona el
> `.vcxproj`), pero además compila los ejemplos congelados de III/SA —y `IIIExample` sigue
> escribiendo en su ruta antigua de `GTA III`—, así que para el día a día usa el `.slnf`.

- Añadir un archivo `.cs` a `GTABridge\` **no requiere tocar ningún `.csproj`**: los proyectos son
  SDK-style y compilan todo lo que haya en la carpeta.
- Las dependencias (EasyHook, `System.Memory`…) se restauran con NuGet automáticamente.

### ¿Y si uso MSBuild de Visual Studio?

Funciona, siempre que la instalación de VS tenga el componente **.NET SDK** (Instalador de Visual
Studio → *Componentes individuales* → *.NET SDK*). Sin ese componente, el MSBuild de VS no sabe
resolver `Microsoft.NET.Sdk` y falla con:

```
error MSB4236: El SDK "Microsoft.NET.Sdk" especificado no se pudo encontrar.
```

Dos salidas:

1. **Usar `dotnet build`** (recomendado; es lo que usa la CI).
2. Darle a VS el SDK del sistema (sólo si no puedes instalar el componente):

   ```powershell
   $env:MSBuildSDKsPath = (Join-Path (Split-Path (Get-Command dotnet).Source) "sdk\<version>\Sdks")
   $env:MSBuildEnableWorkloadResolver = "false"
   ```

   Se puede comprobar cuál es la ruta con `dotnet --list-sdks`.

> El proyecto **C++/CLI** (`GTABridgeLoader`) no se compila con `dotnet build`: usa MSBuild de VS (§6).

---

## 3. Desplegar en el juego

`Build` **no** copia nada a la carpeta del juego. El único camino es el target `Deploy`, que necesita
saber dónde desplegar. Hay dos formas, la misma variable:

**A. `local.props`** (recomendado; no se versiona):

```powershell
Copy-Item local.props.example local.props
notepad local.props
```

```xml
<Project>
  <PropertyGroup>
    <!-- La carpeta de PLUGINS: donde está GTABridge.dll, dentro del juego. -->
    <GTABRIDGE_GAME_FOLDER>D:\Juegos\GTA Vice City\GTABridge</GTABRIDGE_GAME_FOLDER>
  </PropertyGroup>
</Project>
```

**B. variable de entorno** (útil en scripts):

```powershell
$env:GTABRIDGE_GAME_FOLDER = "D:\Juegos\GTA Vice City\GTABridge"
dotnet build GTABridge.Managed.slnf -t:Deploy
```

Qué copia cada proyecto:

| Proyecto | Qué despliega |
|---|---|
| `GTABridge` | El runtime completo: `GTABridge.dll`, `.pdb`, `EasyHook*.dll`, `System.*.dll` |
| Cada mod | Su `X.net.dll` + `.pdb`, y la copia recién compilada de `GTABridge.dll` |

Con el juego **abierto** la copia puede fallar (`Access denied`): cierra `gta-vc.exe` antes de
desplegar.

Después, arranca `gta-vc.exe` **desde su carpeta** y mira el log
(`GTABridge\logs\gtabridge-<fecha>.log`): la primera línea lleva la versión y la última del arranque,
`hooks: 10 | plugins: N`. `hooks: 0` significa que el `.exe` no es VC 1.0 EN (o que el *fingerprint*
no coincide): el SDK no instala nada.

### 3.1 Bucle de desarrollo (`dev.ps1`)

Para no repetir "parar el juego -> build -> Deploy -> arrancar -> cargar partida" en cada cambio:

```powershell
.\dev.ps1                    # vigila, compila, despliega y relanza al guardar
.\dev.ps1 -Once -NoLaunch    # una pasada (CI, comprobar el script)
.\dev.ps1 -NoRestart         # no cierra el juego: lo cierras tu y pulsas Enter
.\dev.ps1 -Once -Smoke       # arranca con GTABRIDGE_SMOKE=1
.\dev.ps1 -Project MiMod\MiMod.csproj   # vigila/despliega un solo mod
```

Lee `GameFolder` igual que `Deploy` (primero `local.props`, luego `GTABRIDGE_GAME_FOLDER`) y deriva
`gta-vc.exe` de la carpeta padre; `-GameExe` lo sobreescribe. Si el juego está abierto, lo cierra
**antes** de copiar (mantiene los DLL bloqueados) y lo relanza al terminar: guarda la partida antes
de tocar código, porque el cierre no pregunta. No hay hot-reload real: los assemblies no se pueden
descargar del AppDomain, así que cada cambio es un relanzamiento.

---

## 4. Estructura del build

| Archivo | Qué hace |
|---|---|
| `Directory.Build.props` | `net48`, `x86`, `LangVersion 7.3`, versión, `GameFolder` |
| `Directory.Build.targets` | Target `Deploy` de los mods **del repo** |
| `local.props` | Overrides de la máquina (gitignored) |
| `GTABridge.Managed.slnf` | Solución filtrada para `dotnet build` |
| `.editorconfig` | Estilo y severidades de analyzers |
| `pack.ps1` | Construye los `.nupkg` (§8) |
| `packaging/GTABridge.VC/` | Csproj del paquete + `build/*.props`/`*.targets` |
| `packaging/GTABridge.VC.Templates/` | Csproj del paquete de plantillas |
| `templates/gtabridge-plugin/` | Plantilla `dotnet new` (fuente de ese paquete) |

**Versión:** `<Version>` vive en `Directory.Build.props`. `AssemblyVersion` se queda
deliberadamente en `1.0.0.0`: el assembly no está firmado con nombre fuerte y el binding es por
nombre simple, así que subirlo en un *minor* no aporta nada y sí puede romper. Lo que ve el usuario
(banner y log) es `FileVersion`/`InformationalVersion`.

**`Properties\AssemblyInfo.cs`:** ya no existe. Los proyectos SDK-style generan los atributos de
assembly (`AssemblyVersion`, `FileVersion`, `InformationalVersion`, `Title`…) desde las propiedades
del `.csproj`, así que mantener el archivo a mano solo producía duplicados (`CS0579`). Si algún día
hace falta un atributo que el SDK no genera (`InternalsVisibleTo`, por ejemplo), se añade en un
`.cs` suelto, **no** reactivando `AssemblyInfo.cs`.

---

## 5. Problemas conocidos

| Síntoma | Causa / solución |
|---|---|
| `MSB3644: no se encontraron las referencias para .NETFramework,Version=v4.8` | Falta el *Developer Pack* de 4.8. Instálalo o añade `/p:TargetFrameworkRootPath=...`. |
| `MSB4236: El SDK "Microsoft.NET.Sdk" ... no se pudo encontrar` | MSBuild de VS sin el componente .NET SDK. Usa `dotnet build` (§2). |
| `ERROR al compilar` en `Deploy`: *GTABRIDGE_GAME_FOLDER no está definido* | Falta `local.props` o la variable de entorno (§3). |
| `Access denied` al desplegar | El juego está abierto. |
| El plugin carga una versión vieja del SDK | Compilaste sólo el mod sin `Deploy`: el target copia también `GTABridge.dll` recién compilado. Si sigues viéndolo, comprueba la ruta de `GameFolder`. |

---

## 6. El loader (C++/CLI) — MSBuild de Visual Studio

`GTABridgeLoader` no se ha tocado y se compila aparte (no entra en la solución filtrada):

```powershell
$MSB = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $MSB GTABridgeLoader\GTABridgeLoader.vcxproj /p:Configuration=Debug /p:Platform=Win32 `
  /p:PlatformToolset=v145 /p:WindowsTargetPlatformVersion=10.0.26100.0 `
  /p:OutDir="$env:TEMP\opencode\loader\" /v:minimal /nologo
```

- El `.vcxproj` pide `v141` y SDK `10.0.17763.0`, que es probable que no tengas: pasa
  `PlatformToolset` y `WindowsTargetPlatformVersion` con lo que haya instalado (`v145` /
  `10.0.26100.0` en VS 18).
- `OutDir` es obligatorio porque el del proyecto es una ruta fija que puede no existir.
- Salida: `GTABridgeLoader.asi` → se copia a la **raíz** del juego (junto a `gta-vc.exe`), no a
  `GTABridge\`.

El binario compilado se versiona en `GTABridgeLoader\prebuilt\GTABridgeLoader.asi` para que el
paquete NuGet y la CI puedan empaquetarlo sin el toolset de C++/CLI. `release.ps1` copia ahí el
binario recién compilado si lo encuentra y **falla** si no hay ninguno. `dotnet build -t:Deploy`
lo copia junto a `gta-vc.exe`; el usuario final no descarga nada aparte.

---

## 7. Empezar un mod nuevo

### Con la plantilla (recomendado)

Con el paquete publicado en nuget.org:

```powershell
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod --Author "Tu nombre"
```

Si trabajas desde el repo (o el paquete aún no está publicado), genera los paquetes e instala la
plantilla desde la salida local (una vez por versión):

```powershell
.\pack.ps1
$tpl = Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1
dotnet new install $tpl.FullName

dotnet new gtabridge-plugin -n MiMod --Author "Tu nombre"
```

La plantilla añade `..\artifacts` como fuente adicional **solo si la carpeta existe**, así que un
proyecto creado en la **raíz** del repo (`SDK\MiMod`) restaura sin tocar nada. Si lo creas en otra
carpeta, pásale la ruta absoluta:

```powershell
dotnet new gtabridge-plugin -n MiMod --Artifacts C:\ruta\al\SDK\artifacts
```

En ambos casos, el proyecto trae `PackageReference GTABridge.VC`, `Plugin.cs`, `.gitignore` y
`local.props.example`. Después:

```powershell
cd MiMod
Copy-Item local.props.example local.props   # y edita la carpeta de plugins
dotnet build -t:Deploy
```

### A mano

El `.csproj` **completo** es esto:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net48</TargetFramework>
    <PlatformTarget>x86</PlatformTarget>
    <LangVersion>7.3</LangVersion>
    <OutputType>Library</OutputType>

    <AssemblyName>MiMod.net</AssemblyName>
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
  </PropertyGroup>

  <PropertyGroup Condition="Exists('..\artifacts')">
    <RestoreAdditionalProjectSources>$(RestoreAdditionalProjectSources);..\artifacts</RestoreAdditionalProjectSources>
  </PropertyGroup>

  <ItemGroup>
    <!-- Referencias de framework: no viajan dentro de un paquete NuGet. -->
    <Reference Include="System.Windows.Forms" />
    <Reference Include="System.Drawing" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="GTABridge.VC" Version="1.*" />
  </ItemGroup>
</Project>
```

`AssemblyName` y las `Reference` se declaran **también** aquí, no solo en el paquete: en el primer
`dotnet build`, MSBuild restaura el paquete y evalúa el proyecto en la misma pasada, así que sus
`.props`/`.targets` todavía no existen. Sin estas líneas el primer build fallaría (`Keys` sin
`System.Windows.Forms`) o generaría `MiMod.dll` en vez de `MiMod.net.dll`. El paquete los repite
como red de seguridad para el resto de builds.

La versión del `PackageReference` es **flotante** (`1.*`) a propósito: la plantilla no puede
clavarse a una versión concreta del SDK porque se quedaría atrás en la siguiente publicación y el
mod compilaría contra una API vieja sin avisar. Si quieres congelarla, cámbiala en tu proyecto.

Si el mod vive **dentro de este repo** (como los plugins de desarrollo), no uses el paquete: `ProjectReference` a
`GTABridge\GTABridge.csproj`, `<GTABridgeDeploy>true</GTABridgeDeploy>` y
`<AssemblyName>X.net</AssemblyName>`; `Directory.Build.props` pone el resto.

### El plugin es una clase

```csharp
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

[PluginInfo(Author = "yo", Version = "1.0", Id = "MiMod", Game = "VC")]
public class MiMod : VCPlugin
{
    public MiMod() { GameTicking += OnTick; }   // tick por frame, hilo del juego

    private void OnTick()
    {
        if (IsKeyJustPressed(Keys.F5)) { /* ... */ }
    }
}
```

- **No llames a `VCPlugin.PluginInit()`**: el loader lo hace una sola vez por proceso antes de
  construir los plugins. (El andamiaje `PluginVC\` antiguo lo pedía y por eso se retiró.)
- Tick → `GameTicking`; dibujo por frame → eventos estáticos `GameEvents.Draw` / `GameEvents.DrawHud`
  (`Draw` va antes del HUD del juego, `DrawHud` después: úsalo para un HUD encima del radar).
- Teclas: `IsKeyJustPressed` / `IsKeyJustReleased` (transiciones reales), `IsKeyPressed` (estado).
- Compila con `dotnet build -t:Deploy` (§3) y arranca el juego desde su carpeta.

---

## 8. Empaquetar el SDK (NuGet)

```powershell
.\pack.ps1                    # Release -> artifacts\
.\pack.ps1 -Version 1.0.0     # sobreescribe <Version> de Directory.Build.props
```

| Paquete | Contenido |
|---|---|
| `GTABridge.VC.<versión>.nupkg` | `lib/net48/GTABridge.dll` + `.xml`, `build/` (target `Deploy`, nombre `X.net.dll`, referencias de framework) y `build/native/` (nativas de EasyHook) |
| `GTABridge.VC.Templates.<versión>.nupkg` | plantilla `dotnet new gtabridge-plugin` |

`GTABridge.xml` se genera **solo al empaquetar** (con `NoWarn=1591`), no en el build normal: la
cobertura completa de sumarios llega en la Fase 4.

### Onboarding desde nuget.org (recomendado)

```powershell
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod --Author "Tu nombre"
cd MiMod
Copy-Item local.props.example local.props
dotnet build -t:Deploy
```

El proyecto restaura `GTABridge.VC` de nuget.org; no hace falta `artifacts\`.

### Onboarding con paquetes locales (repo o sin conexión)

Si trabajas con un build local del SDK (o no hay red), `GTABridge.VC` y
`GTABridge.VC.Templates` se generan con `pack.ps1` y se instalan desde `artifacts\`. El flujo
completo, en orden:

```powershell
.\pack.ps1                                      # artifacts\GTABridge.VC.*.nupkg
$tpl = Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1
dotnet new install $tpl.FullName

dotnet new gtabridge-plugin -n MiMod            # en la raíz: ..\artifacts se añade si existe
cd MiMod
Copy-Item local.props.example local.props       # y edita la carpeta de plugins del juego
dotnet build -t:Deploy
```

Si el proyecto no vive dentro del repo, fija la carpeta de paquetes al crearlo
(`--Artifacts C:\ruta\al\SDK\artifacts`). La plantilla escribe esa ruta en el `.csproj` y solo
añade la fuente si la carpeta existe:

```xml
<PropertyGroup Condition="Exists('C:\ruta\al\SDK\artifacts')">
  <RestoreAdditionalProjectSources>$(RestoreAdditionalProjectSources);C:\ruta\al\SDK\artifacts</RestoreAdditionalProjectSources>
</PropertyGroup>
```

No hay `nuget.config`: no se toca la configuración global de NuGet, y el proyecto restaura de
nuget.org cuando `artifacts\` no existe. El resto de dependencias (`EasyHook`, `System.*`) siguen
viniendo de nuget.org; "offline" aquí significa *sin publicar GTABridge*, no sin red.

---

## 9. Tests (fuera del juego)

`GTABridge.Tests` es un proyecto xUnit (`net48`, x86) que comprueba lo que **no** necesita
`gta-vc.exe`:

| Grupo | Qué fija |
|---|---|
| `MemoryTests` | lecturas/escrituras, bits, cadenas, `MakeNop`, `CallVirtualFunction` |
| `LayoutTests` | tamaños `_Size` de los 60+ structs, offsets de campos y `Marshal.SizeOf` de los blittable |
| `ScriptingTests` | encoding SCM: tags 0x01..0x06, `GlobalVar`/`LocalVar`/`ScriptString` |
| `MathTests` | operadores de `CVector` componente a componente, `CRGBA`, `CMatrix` |
| `AddrTests` | tabla embebida `offsets.json` (round-trip, espacio de usuario) |
| `PluginTests` | `SafeInvoke`, descubrimiento de la clase base y reglas del manifiesto |
| `DiagnosticsTests` | niveles, retención, `GTABRIDGE_LOG*`, `GTABRIDGE_DISABLE`, caché de duplicados |
| `SourceCompilerTests` | que un plugin en `.cs` compila contra las referencias del SDK; con toolchain, que admite C# moderno |
| `AllocationTests` | que el dispatch de eventos y `Memory.CallFunction` no asignan memoria (0 B/llamada) |
| `GameInfoTests` | ejecutable desconocido/inexistente y, **si hay juego**, fingerprint y bytes de las funciones |

```powershell
dotnet test GTABridge.Tests\GTABridge.Tests.csproj
dotnet test GTABridge.Tests\GTABridge.Tests.csproj --filter "FullyQualifiedName~LayoutTests"
```

Los tests que necesitan el ejecutable buscan `GTABRIDGE_VC_EXE` y, si no, la ruta típica de
instalación; cuando no hay ninguna **no fallan**: se saltan. Eso es lo que permite que la CI
(`.github/workflows/ci.yml`, `windows-latest`) esté verde sin juego.

**No toques un tipo con delegados nativos en un test fuera del juego.** `CQuaternion`,
`CWheel`… inicializan campos estáticos con `Marshal.GetDelegateForFunctionPointer(0x4DFD30…)`
y, fuera de `gta-vc.exe`, esa dirección no está mapeada: se produce una AV nativa (0xC0000005)
que `try/catch` **no** captura. Los tamaños de esos tipos se comprueban con sus constantes
(`LayoutTests`), que no inicializan la clase.

---

## 10. Release

```powershell
.\release.ps1 -Version 1.0.0                # tests + paquetes + zip + Studio (no publica)
.\release.ps1 -Version 1.0.0 -Tag           # además crea el tag v1.0.0
.\release.ps1 -Version 1.0.0 -Tag -Publish  # además crea el borrador de release con gh
.\release.ps1 -Version 1.0.0 -Update -Publish # reemplaza los assets de un release ya publicado
```

El script exige árbol limpio y rama `master`, comprueba que existe el loader precompilado, pasa los
tests, empaqueta con `pack.ps1`, publica GTABridge Studio con `pack-studio.ps1`, publica GTABridge
Designer con `pack-designer.ps1` y deja `artifacts\GTABridge.VC-<versión>.zip` con
`GTABridgeLoader.asi` en la raíz y la carpeta `GTABridge\` con el runtime completo. **El zip no lleva
mods de fábrica**: ni smoke ni proyectos de prueba. También deja `GTABridgeLoader.asi` suelto,
`GTABridge.Studio-<versión>.zip` y `GTABridge.Designer-<versión>.zip`. Con `-Tag`
etiqueta; con `-Publish` empuja el tag y abre el borrador de release en GitHub con `gh`, adjuntando
el zip, Studio, el diseñador, el loader y los `.nupkg`; las notas se revisan y se publican a mano.
Con `-Update` no se crea ningún tag: se reconstruyen los artefactos y se reemplazan los assets del
release existente.

> La rama de este worktree puede no llamarse `master`: pasa `-Branch "ete-okkk/SDK"` (o la tuya).

Antes de publicar hay una puerta **humana** que la CI no puede cubrir:

1. En partida, con `GTABRIDGE_SMOKE=1` (o pulsando **F7**), `GTABridge.Smoke` escribe `SMOKE OK`
   en el log (eventos por frame, overlay D3D8, un vehículo de cada subtipo y las asignaciones por
   frame). El veredicto **llega unos segundos después** de las comprobaciones: la sonda de
   asignaciones necesita 180 frames reales, así que no cierres ni pauses el juego en cuanto veas
   la última comprobación (el log avisa con `midiendo asignaciones: …`). La puerta es
   **< 64 KB/frame** (la referencia medida es **3.176 B/frame** con seis plugins); se puede apretar
   con `GTABRIDGE_SMOKE_MAX_ALLOC_KB=32` y el log imprime siempre el presupuesto vigente.
2. Guardar y cargar partida, y entrar/salir de una cutscene. Con `GTABRIDGE_SMOKE=guided` el log deja
   evidencia de esos pasos (`RestartGame`, el `GTAVCsf#.b` recién escrito, transiciones de cutscene y
   del estado del jugador) para adjuntar al reporte.
3. Abrir el zip y comprobar que solo lleva `GTABridgeLoader.asi` y la carpeta `GTABridge\`:
   ni `GTABridge.Smoke.net.dll` ni ningún otro `.net.dll` de fábrica.


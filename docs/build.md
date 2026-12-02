# Compilar y desplegar GTASDK.NET

> **Alcance:** GTA Vice City **1.0 EN**, .NET Framework **4.8**, **x86**.
> Esta página es para quien va a tocar el SDK o los mods de ejemplo, no para instalar el mod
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
dotnet build GTASDK.NET.Managed.slnf              # SDK + los 4 mods, Debug
dotnet build GTASDK.NET.Managed.slnf -c Release   # Release
dotnet build GTASDK.NET.Managed.slnf -t:Deploy    # compila y copia a la carpeta del juego
```

`GTASDK.NET.Managed.slnf` es una **filtro de solución**: la solución real (`GTASDK.NET.sln`) sin el
proyecto C++/CLI, que no lo entiende el SDK de .NET. El SDK y los cuatro mods salen en
`<proyecto>\bin\<Configuración>\`.

> `dotnet build GTASDK.NET.sln` también funciona (la configuración `Any CPU` no selecciona el
> `.vcxproj`), pero además compila los ejemplos congelados de III/SA —y `IIIExample` sigue
> escribiendo en su ruta antigua de `GTA III`—, así que para el día a día usa el `.slnf`.

- Añadir un archivo `.cs` a `GTASDKNET\` **no requiere tocar ningún `.csproj`**: los proyectos son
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

> El proyecto **C++/CLI** (`GTASDKLoader`) no se compila con `dotnet build`: usa MSBuild de VS (§6).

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
    <!-- La carpeta de PLUGINS: donde está GTASDKNET.dll, dentro del juego. -->
    <GTASDK_GAME_FOLDER>D:\Juegos\GTA Vice City\GTASDK.NET</GTASDK_GAME_FOLDER>
  </PropertyGroup>
</Project>
```

**B. variable de entorno** (útil en scripts):

```powershell
$env:GTASDK_GAME_FOLDER = "D:\Juegos\GTA Vice City\GTASDK.NET"
dotnet build GTASDK.NET.Managed.slnf -t:Deploy
```

Qué copia cada proyecto:

| Proyecto | Qué despliega |
|---|---|
| `GTASDKNET` | El runtime completo: `GTASDKNET.dll`, `.pdb`, `EasyHook*.dll`, `System.*.dll` |
| Cada mod | Su `X.net.dll` + `.pdb`, y la copia recién compilada de `GTASDKNET.dll` |

Con el juego **abierto** la copia puede fallar (`Access denied`): cierra `gta-vc.exe` antes de
desplegar.

Después, arranca `gta-vc.exe` **desde su carpeta** y mira el log
(`GTASDK.NET\logs\gtasdk-<fecha>.log`): la primera línea lleva la versión y la última del arranque,
`hooks: 10 | plugins: N`. `hooks: 0` significa que el `.exe` no es VC 1.0 EN (o que el *fingerprint*
no coincide): el SDK no instala nada.

---

## 4. Estructura del build

| Archivo | Qué hace |
|---|---|
| `Directory.Build.props` | `net48`, `x86`, `LangVersion 7.3`, versión, `GameFolder` |
| `Directory.Build.targets` | Target `Deploy` de los mods **del repo** |
| `local.props` | Overrides de la máquina (gitignored) |
| `GTASDK.NET.Managed.slnf` | Solución filtrada para `dotnet build` |
| `.editorconfig` | Estilo y severidades de analyzers |
| `pack.ps1` | Construye los `.nupkg` (§8) |
| `packaging/GTASDK.NET.VC/` | Csproj del paquete + `build/*.props`/`*.targets` |
| `packaging/GTASDK.NET.VC.Templates/` | Csproj del paquete de plantillas |
| `templates/gtasdk-vc-plugin/` | Plantilla `dotnet new` (fuente de ese paquete) |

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
| `ERROR al compilar` en `Deploy`: *GTASDK_GAME_FOLDER no está definido* | Falta `local.props` o la variable de entorno (§3). |
| `Access denied` al desplegar | El juego está abierto. |
| El plugin carga una versión vieja del SDK | Compilaste sólo el mod sin `Deploy`: el target copia también `GTASDKNET.dll` recién compilado. Si sigues viéndolo, comprueba la ruta de `GameFolder`. |

---

## 6. El loader (C++/CLI) — MSBuild de Visual Studio

`GTASDKLoader` no se ha tocado y se compila aparte (no entra en la solución filtrada):

```powershell
$MSB = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $MSB GTASDKLoader\GTASDKLoader.vcxproj /p:Configuration=Debug /p:Platform=Win32 `
  /p:PlatformToolset=v145 /p:WindowsTargetPlatformVersion=10.0.26100.0 `
  /p:OutDir="$env:TEMP\opencode\loader\" /v:minimal /nologo
```

- El `.vcxproj` pide `v141` y SDK `10.0.17763.0`, que es probable que no tengas: pasa
  `PlatformToolset` y `WindowsTargetPlatformVersion` con lo que haya instalado (`v145` /
  `10.0.26100.0` en VS 18).
- `OutDir` es obligatorio porque el del proyecto es una ruta fija que puede no existir.
- Salida: `GTASDKLoader.asi` → se copia a la **raíz** del juego (junto a `gta-vc.exe`), no a
  `GTASDK.NET\`.

---

## 7. Empezar un mod nuevo

### Con la plantilla (recomendado)

```powershell
dotnet new install GTASDK.NET.VC.Templates
dotnet new gtasdk-vc-plugin -n MiMod --Author "Tu nombre"
```

Genera el proyecto con `PackageReference GTASDK.NET.VC`, `Plugin.cs`, `.gitignore` y
`local.props.example`. Después:

```powershell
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

  <ItemGroup>
    <!-- Referencias de framework: no viajan dentro de un paquete NuGet. -->
    <Reference Include="System.Windows.Forms" />
    <Reference Include="System.Drawing" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="GTASDK.NET.VC" Version="1.1.0" />
  </ItemGroup>
</Project>
```

`AssemblyName` y las `Reference` se declaran **también** aquí, no solo en el paquete: en el primer
`dotnet build`, MSBuild restaura el paquete y evalúa el proyecto en la misma pasada, así que sus
`.props`/`.targets` todavía no existen. Sin estas líneas el primer build fallaría (`Keys` sin
`System.Windows.Forms`) o generaría `MiMod.dll` en vez de `MiMod.net.dll`. El paquete los repite
como red de seguridad para el resto de builds.

Si el mod vive **dentro de este repo** (como `VCTest`), no uses el paquete: `ProjectReference` a
`GTASDKNET\GTASDKNET.csproj`, `<GTASDKDeploy>true</GTASDKDeploy>` y
`<AssemblyName>X.net</AssemblyName>`; `Directory.Build.props` pone el resto.

### El plugin es una clase

```csharp
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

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
.\pack.ps1 -Version 1.2.0     # sobreescribe <Version> de Directory.Build.props
```

| Paquete | Contenido |
|---|---|
| `GTASDK.NET.VC.<versión>.nupkg` | `lib/net48/GTASDKNET.dll` + `.xml`, `build/` (target `Deploy`, nombre `X.net.dll`, referencias de framework) y `build/native/` (nativas de EasyHook) |
| `GTASDK.NET.VC.Templates.<versión>.nupkg` | plantilla `dotnet new gtasdk-vc-plugin` |

`GTASDKNET.xml` se genera **solo al empaquetar** (con `NoWarn=1591`), no en el build normal: la
cobertura completa de sumarios llega en la Fase 4.

Para probar sin publicar en nuget.org, instala la plantilla desde el `.nupkg` y añade `artifacts\`
como fuente local en el `nuget.config` del mod:

```powershell
dotnet new install .\artifacts\GTASDK.NET.VC.Templates.1.1.0.nupkg
```

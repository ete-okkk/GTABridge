GTABridgeDocs.page({
  id: 'plantilla-proyecto',
  group: 'empezar',
  title: 'Plantilla de proyecto (.csproj)',
  order: 2,
  summary: 'Crea un plugin con dotnet new y mira el .csproj completo que genera.',
  tags: ['csproj', 'proyecto', 'plantilla', 'dotnet', 'net48', 'x86', 'nuget', 'post-build', 'assemblyname'],
  body: `
<h1>Plantilla de proyecto (.csproj)</h1>
<p class="lead">La forma recomendada es la plantilla oficial: crea el proyecto, compila y despliega
sin escribir XML. Abajo tienes el <code>.csproj</code> exacto que genera, por si prefieres hacerlo a
mano.</p>

<div class="callout tip">
  <span class="callout-title">Requisitos</span>
  <b>.NET SDK 6.0 o superior</b>, <b>.NET Framework 4.8</b> (developer pack) y el paquete
  <code>GTABridge.VC</code>. El destino es siempre <b>net48</b> y <b>x86</b> (el juego es de 32
  bits), con <b>C# 7.3</b>.
</div>

<div class="callout warn">
  <span class="callout-title">Todavía no está en nuget.org</span>
  <code>dotnet new install GTABridge.VC.Templates</code> falla porque el paquete no existe en
  nuget.org, y el proyecto generado falla en <code>dotnet restore</code> con <code>NU1101</code>.
  Genera los paquetes locales y usa el <code>.nupkg</code> de <code>artifacts\</code>.
</div>

<h2>1. Crear el proyecto</h2>
${Docs.bash`
.\pack.ps1
$tpl = Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1
dotnet new install $tpl.FullName

dotnet new gtabridge-plugin -n MiMod --Author "Tu nombre"
cd MiMod
Copy-Item local.props.example local.props   # y edita la carpeta de plugins
dotnet build -t:Deploy
`}
<p>La plantilla genera <code>MiMod.csproj</code>, <code>Plugin.cs</code>, <code>.gitignore</code>,
<code>local.props.example</code> y <code>README.md</code>. El assembly sale como
<code>MiMod.net.dll</code>: el loader solo carga <code>*.net.dll</code>.</p>
<p>El <code>.csproj</code> añade <code>..\artifacts</code> como fuente adicional <b>solo si la
carpeta existe</b>, así que un proyecto creado en la <b>raíz</b> del repo restaura
<code>GTABridge.VC</code> sin tocar la configuración global de NuGet. Si creas el proyecto en otra
carpeta, pasa la ruta absoluta:</p>
${Docs.bash`
dotnet new gtabridge-plugin -n MiMod --Artifacts C:\ruta\al\SDK\artifacts
`}

<h2>2. Estructura</h2>
${Docs.text`
MiMod\\
├── MiMod.csproj
├── Plugin.cs
├── local.props          <- GTABRIDGE_GAME_FOLDER (no se versiona)
└── bin\\Debug\\MiMod.net.dll
`}

<h2>3. MiMod.csproj</h2>
${Docs.xml`
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net48</TargetFramework>
    <PlatformTarget>x86</PlatformTarget>
    <LangVersion>7.3</LangVersion>
    <OutputType>Library</OutputType>
    <RootNamespace>MiMod</RootNamespace>

    <!-- El loader solo carga *.net.dll. -->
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
    <!-- Versión flotante: la plantilla no se clava a una versión concreta del SDK. -->
    <PackageReference Include="GTABridge.VC" Version="1.*" />
  </ItemGroup>

</Project>
`}
<p><code>AssemblyName</code> y las <code>Reference</code> se declaran también aquí (no solo en el
paquete): en el primer <code>dotnet build</code> MSBuild restaura el paquete y evalúa el proyecto en
la misma pasada, así que sus <code>.props</code>/<code>.targets</code> todavía no existen.</p>

<h2>4. Plugin.cs</h2>
<p>La plantilla usa la fachada <code>Game</code> y el ciclo de vida de <code>IPlugin</code> (el loader
llama a <code>OnTick</code>/<code>OnDraw</code>/<code>Shutdown</code>; no hay que suscribirse a
mano).</p>
${Docs.csharp`
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

namespace MiMod
{
    [PluginInfo(
        Id = "MiMod",
        Name = "MiMod",
        Author = "Tu nombre",
        Version = "1.0.0",
        Game = "VC",
        Hotkeys = "G,R",
        Description = "Plugin generado por la plantilla de GTABridge.")]
    public class Plugin : VCPlugin, IPlugin
    {
        private readonly Config _config = Settings.Get<Config>();

        public void OnTick()
        {
            if (!Game.IsPlaying)                             // menú, carga, muerte...
                return;

            if (Game.Input.IsKeyJustPressed(Keys.G))
            {
                Model vehiculo;
                if (Model.TryFind(_config.Vehiculo, out vehiculo))
                {
                    CVehicle coche = Game.SpawnVehicle(vehiculo); // pide, carga, crea y coloca
                    if (coche != null)
                        Diagnostics.Info("vehiculo " + vehiculo + " creado");
                }
                else
                    Diagnostics.Warn("MiMod.json: '" + _config.Vehiculo +
                        "' no es un modelo de este juego");
            }

            if (Game.Input.IsKeyJustPressed(Keys.R))
                Settings.Reload(_config);                    // relee MiMod.json
        }

        public void OnDraw()
        {
            Game.Hud.Print("G: crear " + _config.Vehiculo + "   R: recargar config", 20f, 20f);
        }

        public void Shutdown() { }
    }

    public sealed class Config
    {
        public string Vehiculo = "infernus";
    }
}
`}

<h2>5. Compilar y desplegar</h2>
${Docs.bash`
dotnet build                 # solo compila (bin\\Debug\\MiMod.net.dll)
dotnet build -t:Deploy       # compila y copia el plugin + GTABridge.dll a la carpeta del juego
`}
<div class="callout tip">
  <span class="callout-title">Se copia solo</span>
  <code>Deploy</code> lee <code>GTABRIDGE_GAME_FOLDER</code> de <code>local.props</code> o del entorno y
  deja <code>MiMod.net.dll</code> (y el <code>GTABridge.dll</code> recién compilado) en la carpeta de
  plugins. Arranca <code>gta-vc.exe</code> desde su carpeta.
</div>

<div class="callout warn">
  <span class="callout-title">Dentro del repo del SDK</span>
  Si el mod vive en este repositorio (como los ejemplos), no uses el paquete: referencia el proyecto
  <code>..\\GTABridge\\GTABridge.csproj</code>, pon <code>&lt;GTABridgeDeploy&gt;true&lt;/GTABridgeDeploy&gt;</code>
  y <code>&lt;AssemblyName&gt;X.net&lt;/AssemblyName&gt;</code>. <code>Directory.Build.props</code>
  pone el resto (net48, x86, versión).
</div>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/quickstart"><h3>Quickstart →</h3><p>Compilar el SDK y desplegar.</p></a>
  <a class="card" href="#/tutorial-plugin"><h3>Tu primer plugin →</h3><p>Paso a paso.</p></a>
  <a class="card" href="#/guia-despliegue"><h3>Despliegue y troubleshooting →</h3><p>Cuando algo falla.</p></a>
</div>
`
});

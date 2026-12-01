GTASDKDocs.page({
  id: 'plantilla-proyecto',
  group: 'empezar',
  title: 'Plantilla de proyecto (.csproj)',
  order: 2,
  summary: 'El .csproj completo para que tu plugin compile y se copie solo a la carpeta del juego.',
  tags: ['csproj', 'proyecto', 'plantilla', 'msbuild', 'referencia', 'net48', 'anycpu', 'post-build', 'assemblyname'],
  body: `
<h1>Plantilla de proyecto (.csproj)</h1>
<p class="lead">Copia este fichero, cambia el nombre y tendrás un plugin que compila y se despliega
solo. Es el paso que hace falta para empezar de cero.</p>

<div class="callout info">
  <span class="callout-title">Requisitos</span>
  <b>Visual Studio</b> con MSBuild y el <i>targeting pack</i> de <b>.NET Framework 4.8</b>.
  La plataforma es <b>AnyCPU</b> (el proceso del juego es de 32 bits, así que el JIT genera x86);
  el framework de destino es <b>v4.8</b>.
</div>

<h2>Estructura</h2>
${Docs.text`
MiPlugin\\
├── MiPlugin.csproj
├── MiPlugin.cs
└── Properties\\
    └── AssemblyInfo.cs
`}

<h2>MiPlugin.csproj</h2>
<p>Sustituye <code>MiPlugin</code> por el nombre de tu mod y ajusta <code>GameFolder</code>.</p>
${Docs.xml`
<?xml version="1.0" encoding="utf-8"?>
<Project ToolsVersion="15.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <Import Project="$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props" Condition="Exists('$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props')" />
  <PropertyGroup>
    <Configuration Condition=" '$(Configuration)' == '' ">Debug</Configuration>
    <Platform Condition=" '$(Platform)' == '' ">AnyCPU</Platform>
    <ProjectGuid>{00000000-0000-0000-0000-000000000000}</ProjectGuid>
    <OutputType>Library</OutputType>
    <RootNamespace>MiPlugin</RootNamespace>
    <!-- IMPORTANTE: el nombre DEBE terminar en ".net" -> MiPlugin.net.dll -->
    <AssemblyName>MiPlugin.net</AssemblyName>
    <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>
    <FileAlignment>512</FileAlignment>
    <Deterministic>true</Deterministic>
    <!-- Carpeta del juego donde se despliega el plugin. Se puede sobrescribir: /p:GameFolder=... -->
    <GameFolder Condition=" '$(GameFolder)' == '' ">C:\\Program Files (x86)\\Grand Theft Auto Vice City\\GTASDK.NET\\</GameFolder>
  </PropertyGroup>

  <PropertyGroup Condition=" '$(Configuration)|$(Platform)' == 'Debug|AnyCPU' ">
    <DebugSymbols>true</DebugSymbols>
    <DebugType>full</DebugType>
    <Optimize>false</Optimize>
    <OutputPath>bin\\Debug\\</OutputPath>
    <DefineConstants>DEBUG;TRACE</DefineConstants>
  </PropertyGroup>
  <PropertyGroup Condition=" '$(Configuration)|$(Platform)' == 'Release|AnyCPU' ">
    <DebugType>pdbonly</DebugType>
    <Optimize>true</Optimize>
    <OutputPath>bin\\Release\\</OutputPath>
    <DefineConstants>TRACE</DefineConstants>
  </PropertyGroup>

  <!-- Copia automatica al terminar el build (plugin + GTASDKNET.dll) -->
  <Target Name="CopyToGameFolder" AfterTargets="Build">
    <MakeDir Directories="$(GameFolder)" Condition="!Exists('$(GameFolder)')" />
    <Copy SourceFiles="$(TargetPath)" DestinationFolder="$(GameFolder)" SkipUnchangedFiles="true" />
    <Copy SourceFiles="$(TargetDir)$(TargetName).pdb" DestinationFolder="$(GameFolder)" SkipUnchangedFiles="true" Condition="Exists('$(TargetDir)$(TargetName).pdb')" />
    <!-- Copia tambien el SDK: si el GTASDKNET.dll desplegado queda viejo, el plugin peta con MissingMethodException -->
    <Copy SourceFiles="$(TargetDir)GTASDKNET.dll" DestinationFolder="$(GameFolder)" SkipUnchangedFiles="true" Condition="Exists('$(TargetDir)GTASDKNET.dll')" />
    <Copy SourceFiles="$(TargetDir)GTASDKNET.pdb" DestinationFolder="$(GameFolder)" SkipUnchangedFiles="true" Condition="Exists('$(TargetDir)GTASDKNET.pdb')" />
    <Message Importance="high" Text="Copiado $(TargetFileName) a $(GameFolder)" />
  </Target>

  <ItemGroup>
    <Reference Include="System" />
    <Reference Include="System.Core" />
    <Reference Include="System.Windows.Forms" />   <!-- para el enum Keys -->
    <Reference Include="System.Xml" />
  </ItemGroup>

  <ItemGroup>
    <Compile Include="MiPlugin.cs" />
    <Compile Include="Properties\\AssemblyInfo.cs" />
  </ItemGroup>

  <!-- Opcion A: tienes el repo del SDK -> referencia al proyecto -->
  <ItemGroup>
    <ProjectReference Include="..\\GTASDKNET\\GTASDKNET.csproj">
      <Project>{26a0f3de-4643-494a-8380-9dc6e4a6fef0}</Project>
      <Name>GTASDKNET</Name>
    </ProjectReference>
  </ItemGroup>

  <Import Project="$(MSBuildToolsPath)\\Microsoft.CSharp.targets" />
</Project>
`}

<div class="callout warn">
  <span class="callout-title">Opción B: solo tienes GTASDKNET.dll</span>
  Si no tienes el código del SDK, sustituye el <code>ProjectReference</code> por una referencia
  directa a la DLL compilada:
</div>
${Docs.xml`
<ItemGroup>
  <Reference Include="GTASDKNET">
    <HintPath>..\\GTASDKNET\\bin\\Debug\\GTASDKNET.dll</HintPath>
  </Reference>
</ItemGroup>
`}

<h2>MiPlugin.cs</h2>
${Docs.csharp`
using System;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

[PluginInfo(Author = "tu nombre", Version = "1.0")]
public class MiPlugin : VCPlugin
{
    public MiPlugin(string[] cmdLine)
    {
        GameTicking += OnTick;
        Console.WriteLine("[MiPlugin] cargado");
    }

    private void OnTick()
    {
        if (IsKeyJustPressed(Keys.F5))
            Console.WriteLine("vida = " + CPed.FindPlayerPed().Health);
    }
}
`}

<h2>Properties/AssemblyInfo.cs</h2>
${Docs.csharp`
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("MiPlugin")]
[assembly: AssemblyProduct("MiPlugin")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: ComVisible(false)]
`}

<h2>Compilar</h2>
<p>Desde Visual Studio: <b>Compilar solución</b> (F6). Desde consola:</p>
${Docs.bash`
& "C:\\Program Files\\Microsoft Visual Studio\\18\\Community\\MSBuild\\Current\\Bin\\MSBuild.exe" ^
  MiPlugin\\MiPlugin.csproj /p:Configuration=Debug /v:minimal /nologo
`}

<div class="callout tip">
  <span class="callout-title">Se copia solo</span>
  Al terminar el build, el target <code>CopyToGameFolder</code> deja
  <code>MiPlugin.net.dll</code> (y <code>GTASDKNET.dll</code>) en la carpeta del juego. Solo tienes
  que arrancar <code>gta-vc.exe</code> desde su carpeta.
</div>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/quickstart"><h3>Quickstart →</h3><p>Build del SDK y despliegue.</p></a>
  <a class="card" href="#/tutorial-plugin"><h3>Tu primer plugin →</h3><p>Paso a paso.</p></a>
  <a class="card" href="#/guia-despliegue"><h3>Despliegue y troubleshooting →</h3><p>Cuando algo falla.</p></a>
</div>
`
});

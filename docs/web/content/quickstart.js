GTASDKDocs.page({
  id: 'quickstart',
  group: 'empezar',
  title: 'Quickstart',
  order: 1,
  summary: 'Compila el SDK y el loader, despliega en el juego y arranca tu primer plugin.',
  tags: ['build', 'msbuild', 'deploy', 'instalar', 'loader', 'asi', 'arranque', 'tutorial'],
  body: `
<h1>Quickstart</h1>
<p class="lead">De cero a un plugin corriendo en Vice City. Si ya tienes el SDK compilado, salta a
<a href="#/quickstart">Desplegar</a>.</p>

<h2>Requisitos</h2>
<ul>
  <li><b>Visual Studio</b> con MSBuild (probado con VS 18 / toolset <code>v145</code>).</li>
  <li><b>.NET Framework 4.8</b>. Si la máquina no trae el <i>targeting pack</i>, se suple con el
      paquete NuGet <code>Microsoft.NETFramework.ReferenceAssemblies.net48</code> (ver más abajo).</li>
  <li><b>GTA Vice City 1.0 EN</b> con <i>Ultimate ASI Loader</i> (el juego ya trae <code>vorbisFile.dll</code>).</li>
</ul>

<div class="callout tip">
  <span class="callout-title">¿Vas a escribir un plugin?</span>
  No hace falta que adivines el proyecto: copia la
  <a href="#/plantilla-proyecto">plantilla de proyecto (.csproj)</a>, que ya trae net48, AnyCPU,
  la referencia al SDK y la copia automática a la carpeta del juego.
</div>

<h2>1. Compilar el SDK</h2>${Docs.bash`
$MSB = "C:\\Program Files\\Microsoft Visual Studio\\18\\Community\\MSBuild\\Current\\Bin\\MSBuild.exe"
$REF = "$env:TEMP\\opencode\\nf48\\build\\"

& $MSB GTASDKNET\\GTASDKNET.csproj /p:Configuration=Debug /p:OutputPath=bin\\Debug\\ /p:TargetFrameworkRootPath="$REF" /v:quiet /nologo
`}

<div class="callout warn">
  <span class="callout-title">Sin targeting pack de .NET 4.8</span>
  Sin <code>/p:TargetFrameworkRootPath</code> el build falla con <code>MSB3644</code>. Descarga el
  paquete de referencia (es un <code>.zip</code>) y apunta la propiedad a su carpeta <code>build/</code>.
</div>

<div class="callout tip">
  <span class="callout-title">No toques las carpetas de despliegue</span>
  Pasa siempre <code>/p:OutputPath=bin\\X\\</code> para que el build no escriba en la carpeta del juego
  mientras haces pruebas.
</div>

<h2>2. Compilar el loader (opcional)</h2>
<p>El loader (<code>GTASDKLoader</code>) se convierte en <code>GTASDKLoader.asi</code>. Solo hace falta
recompilarlo si cambia el arranque:</p>
${Docs.bash`
& $MSB GTASDKLoader\\GTASDKLoader.vcxproj /p:Configuration=Debug /p:Platform=Win32 ^
  /p:PlatformToolset=v145 /p:WindowsTargetPlatformVersion=10.0.26100.0 ^
  /p:OutDir="$env:TEMP\\opencode\\loader\\" /p:TargetFrameworkRootPath="$REF" /v:minimal /nologo
`}

<h2>3. Desplegar en el juego</h2>
<p>El juego carga todo desde su carpeta <code>GTASDK.NET</code>:</p>
${Docs.text`
Grand Theft Auto Vice City\\
├── GTASDKLoader.asi                 <- desde %TEMP%\\opencode\\loader\\
└── GTASDK.NET\\
    ├── GTASDKNET.dll                <- GTASDKNET\\bin\\Debug\\
    ├── MiPlugin.net.dll             <- tu plugin (TODO *.net.dll de aquí se carga)
    ├── EasyHook.dll, EasyHook32.dll, EasyLoad32.dll
    └── System.*.dll                 <- Buffers, Collections.Immutable, Memory, ...
`}

<div class="callout danger">
  <span class="callout-title">Versión de API = versión de plugins</span>
  Un <code>GTASDKNET.dll</code> viejo junto a plugins nuevos provoca
  <code>System.MissingMethodException</code> en el constructor del plugin y el plugin
  <b>no se carga</b>. Recompila y vuelve a copiar el SDK a la vez que los plugins.
</div>

<h2>4. Arrancar</h2>
<p>Lanza <code>gta-vc.exe</code> <b>desde su carpeta</b> (doble clic). Si el directorio de trabajo no
contiene <code>gta-vc.exe</code>, el arranque revienta. En la consola deberías ver:</p>
${Docs.text`
[GTASDK.NET] VC 10en | <ruta> | hooks: N | plugins: 1
[GTASDK.NET] loaded MiPlugin.MiPlugin
`}

<table>
  <thead><tr><th>Señal</th><th>Significado</th></tr></thead>
  <tbody>
    <tr><td><code>hooks: 0</code></td><td>El build no es 1.0 EN: <code>GameEvents</code> no enganchó y no habrá eventos.</td></tr>
    <tr><td>Consola vacía</td><td>Mira <code>%TEMP%\\GTASDK.NET.startup.log</code>. Si no existe, <code>Init</code> no corrió (loader/CWD).</td></tr>
    <tr><td>Plugin que "desaparece"</td><td>Excepción en el ctor. Casi siempre SDK desplegado desfasado.</td></tr>
  </tbody>
</table>

<h2>Siguiente paso</h2>
<p>Escribe tu primer hook o suscríbete a un evento:</p>
<div class="card-grid">
  <a class="card" href="#/guia-migracion"><h3>Migración desde Sanny →</h3><p>Traduce tus scripts de Sanny Builder a C#.</p></a>
  <a class="card" href="#/guia-hooks"><h3>Guía de hooks →</h3><p>Detours con acceso al original.</p></a>
  <a class="card" href="#/guia-eventos"><h3>Eventos →</h3><p>InitGame, Draw, DrawHud, teclado.</p></a>
</div>
`
});

GTABridgeDocs.page({
  id: 'studio',
  group: 'guias',
  title: 'GTABridge Studio',
  order: 7,
  summary: 'La app de escritorio: crear, compilar, desplegar y jugar un plugin con botones; galería de ejemplos, tema oscuro y dos idiomas.',
  tags: ['studio', 'gui', 'escritorio', 'winforms', 'plantilla', 'galería', 'tema', 'oscuro', 'idioma', 'actualizaciones'],
  body: `
<h1>GTABridge Studio</h1>
<p class="lead">Studio hace con botones lo que la CLI: <code>dotnet new</code>, <code>local.props</code>
y <code>dotnet build -t:Deploy</code>. Además administra la lista de plugins, enseña el log de la
última partida y comprueba si hay una versión nueva del SDK.</p>

<figure>
  <img src="{{REL}}assets/img/studio-light.png" alt="GTABridge Studio con un proyecto en la lista, la barra de acciones y la salida de dotnet.">
  <figcaption>Ventana principal: proyectos, acciones y la salida de <code>dotnet</code>. El estado de
  la barra inferior confirma el SDK detectado.</figcaption>
</figure>

<h2>Qué hace y qué no</h2>
<table>
  <thead><tr><th>Hace</th><th>No hace</th></tr></thead>
  <tbody>
    <tr>
      <td>Crea un plugin desde la plantilla con nombre, autor, carpeta y versión del paquete.</td>
      <td>No compila por su cuenta: ejecuta <code>dotnet</code> y muestra la salida.</td>
    </tr>
    <tr>
      <td>Lista los proyectos, compila, despliega, lanza el juego y abre el editor.</td>
      <td>No edita código ni carga los assemblies dentro de Studio: para formularios abre GTABridge Designer.</td>
    </tr>
    <tr>
      <td>Genera un proyecto <b>con un ejemplo ya escrito</b> (misión, vehículo o HUD).</td>
      <td>No instala GTA Vice City ni soporta GTA III o San Andreas.</td>
    </tr>
    <tr>
      <td>Activa y desactiva plugins con <code>.disabled</code> y sigue el log en vivo.</td>
      <td>No sustituye a <code>dev.ps1</code>: no hay hot-reload real.</td>
    </tr>
  </tbody>
</table>

<h2>Requisitos</h2>
<ul>
  <li>Windows 10/11.</li>
  <li><b>.NET SDK 8 o superior</b> en el <code>PATH</code> (Studio lanza <code>dotnet build</code>).</li>
  <li>GTA Vice City <b>1.0 EN</b> instalado. Studio no lo instala ni lo distribuye.</li>
  <li>Sin administrador, salvo que el juego esté en <code>Program Files</code>.</li>
</ul>

<h2>Instalar</h2>
<ol>
  <li>Descarga <code>GTABridge.Studio-&lt;versión&gt;.zip</code> (y, si vas a diseñar formularios,
      <code>GTABridge.Designer-&lt;versión&gt;.zip</code>) del
      <a href="https://github.com/ete-okkk/GTABridge/releases">release</a>.</li>
  <li>Descomprímelo donde quieras y ejecuta <code>GTABridge.Studio.exe</code>.</li>
  <li>La primera vez Windows puede avisar de que el ejecutable no está firmado (SmartScreen).</li>
</ol>

<h2>Crear un plugin</h2>
<ol>
  <li><b>Nuevo</b>: nombre, autor, carpeta padre y carpeta de GTA Vice City.</li>
  <li>Elige la <b>versión de GTABridge.VC</b> (<code>1.*</code> sigue la última 1.x).</li>
  <li>Elige un <b>ejemplo</b> (ver abajo) o deja «Vacío»: Studio escribe un <code>Plugin.cs</code>
      mínimo, aunque la plantilla publicada traiga una demo.</li>
  <li>Si eliges «Vacío», escoge la <b>base</b>: <code>Plugin</code> (<code>VCPlugin, IPlugin</code> con
      <code>OnTick</code>/<code>OnDraw</code>/<code>Shutdown</code>) o <code>Script</code> (corrutina
      con <code>Main</code> y <code>Wait</code>). Misión, vehículo y HUD son siempre <code>Script</code>.</li>
  <li><b>Crear</b>: Studio instala la plantilla, genera el proyecto, fija la versión, escribe
      <code>local.props</code>, compila con <code>Deploy</code> y comprueba la versión resuelta.</li>
</ol>

<h3>Galería de ejemplos</h3>
<p>Cada ejemplo <b>solo reescribe <code>Plugin.cs</code></b>: el resto del proyecto no cambia y el
resultado compila tal cual. Son esqueletos cortos, no misiones completas:</p>
<table>
  <thead><tr><th>Ejemplo</th><th>Qué escribe</th></tr></thead>
  <tbody>
    <tr><td><b>Vacío</b></td><td>La base que elijas: un <code>Plugin</code> con <code>OnTick</code>/<code>OnDraw</code>/<code>Shutdown</code> vacíos, o un <code>Script</code> con <code>Main</code> y un <code>Wait.Frames(1)</code> por frame.</td></tr>
    <tr><td><b>Misión</b></td><td><code>Script</code> con <code>Main</code>: espera a que haya partida y deja un texto. Sin ped ni armas.</td></tr>
    <tr><td><b>Vehículo</b></td><td><b>F9</b> crea un Infernus; <code>MissionScope</code> lo limpia a los 5 s.</td></tr>
    <tr><td><b>HUD</b></td><td><b>F9</b> suma uno a un contador y lo pinta con <code>Text.Print</code>.</td></tr>
  </tbody>
</table>
<p>El de vehículo carga el modelo con <code>Streaming.LoadModel</code> antes de crear nada. Todos
compilan contra el SDK sin dependencias extra.</p>

<h2>Juego, Dev loop y versión</h2>
<ul>
  <li><b>Juego</b>: lista los <code>*.net.dll</code> desplegados, permite activarlos o desactivarlos
      sin borrarlos y sigue el log con resaltado de <code>ERROR</code> y accesos directos.</li>
  <li><b>Dev loop</b>: abre <code>dev.ps1</code> en una consola real. Si el juego está abierto,
      avisa antes porque <code>dev.ps1</code> lo cierra al guardar.</li>
  <li><b>Cambiar versión</b>: parchea el <code>.csproj</code>, lanza <code>restore</code>, verifica
      con <code>dotnet list package</code> y hace <b>rollback</b> exacto si algo falla.</li>
  <li><b>Actualizaciones</b>: consulta <code>nuget.org</code>; si hay una versión nueva, la anuncia
      en la barra y ofrece abrir la página del paquete.</li>
</ul>

<h2>Diseñar formularios</h2>
<p>El botón <b>Diseñar</b> abre <b>GTABridge Designer</b>, un proceso <b>x86</b> aparte (los plugins,
<code>GTABridge.dll</code> y EasyHook son de 32 bits), en el formulario del proyecto seleccionado.
Studio usa el único <code>*.Designer.cs</code> o pregunta cuál cuando hay varios; si el proyecto no
tiene formulario, lo dice. El diseñador compila el proyecto, ofrece el cuadro de herramientas de
<code>UiKit</code>, las propiedades y los eventos, guarda el <code>*.Designer.cs</code> y tiene
<b>vista previa</b> (<code>F5</code>). El <code>UiTabControl</code> del kit trae páginas reales: en el
lienzo se cambia de pestaña con un click y se edita el contenido de cada una, como en el
<code>TabControl</code> de Windows Forms. Con el control seleccionado, el menú <b>Control</b> (y el
menú contextual del lienzo) ofrece <b>Add page</b>, <b>Remove page</b> y <b>TabPages...</b>, que abre
un diálogo para agregar, quitar, renombrar y reordenar las pestañas.</p>
<p>Se busca junto a Studio, en una carpeta <code>Designer</code>, en el <code>PATH</code> o en el build
del repositorio; <b>Ajustes &gt; Diseñador</b> fija la ruta. El juego no hace falta para diseñar:
después de guardar, vuelve a Studio y pulsa <b>Compilar</b> o <b>Desplegar</b>.</p>

<h2>Tema e idioma</h2>
<p>En <b>Ajustes</b> hay tema (claro/oscuro) e idioma (español/inglés). El tema se aplica al
instante en el propio diálogo; el idioma se aplica al guardar, sin reiniciar. Las dos preferencias,
como el resto de ajustes, se guardan en
<code>%LOCALAPPDATA%\\GTABridge\\Studio\\projects.json</code> y se recuperan al arrancar.</p>

<figure>
  <img src="{{REL}}assets/img/studio-dark.png" alt="La misma ventana de GTABridge Studio con el tema oscuro.">
  <figcaption>Tema oscuro. Las pestañas y las listas se pintan a juego; la barra de título usa la
  variante oscura de Windows.</figcaption>
</figure>

<h2>Límites conocidos</h2>
<ul>
  <li>Studio corre sobre <code>net8.0-windows</code> con <code>RollForward</code>: funciona con el
      runtime de escritorio instalado aunque no sea exactamente el 8.</li>
  <li>Las barras de desplazamiento y los menús nativos siguen el tema de Windows; no se repintan.</li>
  <li>No hay hot-reload: el loader no puede recargar un assembly y se usa <code>dev.ps1</code>.</li>
  <li>Los ajustes son de la máquina; no se sincronizan entre equipos.</li>
</ul>

<h2>Ver también</h2>
<ul>
  <li><a href="{{REL}}plantilla-proyecto/">La plantilla y el proyecto</a>: qué genera y cómo
      compilarlo a mano.</li>
  <li><a href="{{REL}}tutorial-plugin/">Tutorial: primer plugin</a>.</li>
  <li><a href="{{REL}}ref-comandos/">Comandos de la capa fácil</a>.</li>
</ul>
`
});

GTABridgeDocs.page({
  id: 'studio',
  lang: 'en',
  group: 'guias',
  title: 'GTABridge Studio',
  order: 7,
  summary: 'The desktop app: create, build, deploy and play a plugin with buttons; example gallery, dark theme and two languages.',
  tags: ['studio', 'gui', 'desktop', 'winforms', 'template', 'gallery', 'theme', 'dark', 'language', 'updates'],
  body: `
<h1>GTABridge Studio</h1>
<p class="lead">Studio does with buttons what the CLI does: <code>dotnet new</code>, <code>local.props</code>
and <code>dotnet build -t:Deploy</code>. It also manages the plugin list, shows the log of the
last session and checks whether there is a new SDK version.</p>

<figure>
  <img src="{{REL}}assets/img/studio-light.png" alt="GTABridge Studio with a project in the list, the action bar and the dotnet output.">
  <figcaption>Main window: projects, actions and the <code>dotnet</code> output. The status bar at
  the bottom confirms the detected SDK.</figcaption>
</figure>

<h2>What it does and what it does not</h2>
<table>
  <thead><tr><th>It does</th><th>It does not</th></tr></thead>
  <tbody>
    <tr>
      <td>Creates a plugin from the template with name, author, folder and package version.</td>
      <td>It does not compile on its own: it runs <code>dotnet</code> and shows the output.</td>
    </tr>
    <tr>
      <td>Lists projects, builds, deploys, launches the game and opens the editor.</td>
      <td>It does not edit code or load the assemblies inside Studio: forms are opened with GTABridge Designer.</td>
    </tr>
    <tr>
      <td>Generates a project <b>with an example already written</b> (mission, vehicle or HUD).</td>
      <td>It does not install GTA Vice City or support GTA III or San Andreas.</td>
    </tr>
    <tr>
      <td>Enables and disables plugins with <code>.disabled</code> and follows the log live.</td>
      <td>It does not replace <code>dev.ps1</code>: there is no real hot-reload.</td>
    </tr>
  </tbody>
</table>

<h2>Requirements</h2>
<ul>
  <li>Windows 10/11.</li>
  <li><b>.NET SDK 8 or higher</b> in <code>PATH</code> (Studio runs <code>dotnet build</code>).</li>
  <li>GTA Vice City <b>1.0 EN</b> installed. Studio does not install or distribute it.</li>
  <li>No administrator rights needed, unless the game is in <code>Program Files</code>.</li>
</ul>

<h2>Install</h2>
<ol>
  <li>Download <code>GTABridge.Studio-&lt;version&gt;.zip</code> (and, if you are going to design
      forms, <code>GTABridge.Designer-&lt;version&gt;.zip</code>) from the
      <a href="https://github.com/ete-okkk/GTABridge/releases">release</a>.</li>
  <li>Unzip it wherever you want and run <code>GTABridge.Studio.exe</code>.</li>
  <li>The first time, Windows may warn that the executable is not signed (SmartScreen).</li>
</ol>

<h2>Create a plugin</h2>
<ol>
  <li><b>New</b>: name, author, parent folder and GTA Vice City folder.</li>
  <li>Choose the <b>GTABridge.VC version</b> (<code>1.*</code> follows the latest 1.x).</li>
  <li>Choose an <b>example</b> (see below) or leave "Empty": Studio writes a minimal
      <code>Plugin.cs</code>, even if the published template ships a demo.</li>
  <li>If you choose "Empty", pick the <b>base</b>: <code>Plugin</code> (<code>VCPlugin, IPlugin</code> with
      <code>OnTick</code>/<code>OnDraw</code>/<code>Shutdown</code>) or <code>Script</code> (coroutine
      with <code>Main</code> and <code>Wait</code>). Mission, vehicle and HUD are always <code>Script</code>.</li>
  <li><b>Create</b>: Studio installs the template, generates the project, pins the version, writes
      <code>local.props</code>, builds with <code>Deploy</code> and checks the resolved version.</li>
</ol>

<h3>Example gallery</h3>
<p>Each example <b>only rewrites <code>Plugin.cs</code></b>: the rest of the project does not change
and the result builds as is. They are short skeletons, not complete missions:</p>
<table>
  <thead><tr><th>Example</th><th>What it writes</th></tr></thead>
  <tbody>
    <tr><td><b>Empty</b></td><td>The base you choose: a <code>Plugin</code> with empty <code>OnTick</code>/<code>OnDraw</code>/<code>Shutdown</code>, or a <code>Script</code> with <code>Main</code> and a <code>Wait.Frames(1)</code> per frame.</td></tr>
    <tr><td><b>Mission</b></td><td><code>Script</code> with <code>Main</code>: waits until a game is running and leaves a text. No ped or weapons.</td></tr>
    <tr><td><b>Vehicle</b></td><td><b>F9</b> creates an Infernus; <code>MissionScope</code> cleans it up after 5 s.</td></tr>
    <tr><td><b>HUD</b></td><td><b>F9</b> adds one to a counter and draws it with <code>Text.Print</code>.</td></tr>
  </tbody>
</table>
<p>The vehicle example loads the model with <code>Streaming.LoadModel</code> before creating anything.
All of them build against the SDK with no extra dependencies.</p>

<h2>Game, Dev loop and version</h2>
<ul>
  <li><b>Game</b>: lists the deployed <code>*.net.dll</code>, lets you enable or disable them
      without deleting them and follows the log with <code>ERROR</code> highlighting and shortcuts.</li>
  <li><b>Dev loop</b>: opens <code>dev.ps1</code> in a real console. If the game is open, it warns
      first because <code>dev.ps1</code> closes it on save.</li>
  <li><b>Change version</b>: patches the <code>.csproj</code>, runs <code>restore</code>, verifies
      with <code>dotnet list package</code> and does an exact <b>rollback</b> if anything fails.</li>
  <li><b>Updates</b>: queries <code>nuget.org</code>; if there is a new version, it announces it in
      the bar and offers to open the package page.</li>
</ul>

<h2>Designing forms</h2>
<p>The <b>Design</b> button opens <b>GTABridge Designer</b>, a separate <b>x86</b> process (the
plugins, <code>GTABridge.dll</code> and EasyHook are 32-bit), on the selected project's form. Studio
uses the only <code>*.Designer.cs</code> or asks which one when there are several; if the project has
no form, it says so. The designer builds the project, offers the <code>UiKit</code> toolbox, the
properties and the events, saves the <code>*.Designer.cs</code> and has a <b>preview</b>
(<code>F5</code>). The kit's <code>UiTabControl</code> has real pages: on the canvas a click switches
tab and the content of each page is edited in place, like the Windows Forms <code>TabControl</code>.
With the control selected, the <b>Control</b> menu (and the canvas context menu) offers
<b>Add page</b>, <b>Remove page</b> and <b>TabPages...</b>, which opens a dialog to add, remove,
rename and reorder the tabs.</p>
<p>It is looked for next to Studio, in a <code>Designer</code> folder, on the <code>PATH</code> or in
the repository build; <b>Settings &gt; Designer</b> pins the path. The game is not needed to design:
after saving, go back to Studio and press <b>Build</b> or <b>Deploy</b>.</p>

<h2>Theme and language</h2>
<p>In <b>Settings</b> there is theme (light/dark) and language (Spanish/English). The theme applies
instantly in the dialog itself; the language applies on save, without restarting. Both preferences,
like the rest of the settings, are saved in
<code>%LOCALAPPDATA%\\GTABridge\\Studio\\projects.json</code> and restored on startup.</p>

<figure>
  <img src="{{REL}}assets/img/studio-dark.png" alt="The same GTABridge Studio window with the dark theme.">
  <figcaption>Dark theme. Tabs and lists are painted to match; the title bar uses the Windows dark
  variant.</figcaption>
</figure>

<h2>Known limits</h2>
<ul>
  <li>Studio runs on <code>net8.0-windows</code> with <code>RollForward</code>: it works with the
      installed desktop runtime even if it is not exactly 8.</li>
  <li>Scrollbars and native menus follow the Windows theme; they are not repainted.</li>
  <li>There is no hot-reload: the loader cannot reload an assembly and <code>dev.ps1</code> is used.</li>
  <li>Settings are per machine; they are not synced between computers.</li>
</ul>

<h2>See also</h2>
<ul>
  <li><a href="{{REL}}plantilla-proyecto/">The template and the project</a>: what it generates and how
      to build it by hand.</li>
  <li><a href="{{REL}}tutorial-plugin/">Tutorial: first plugin</a>.</li>
  <li><a href="{{REL}}ref-comandos/">Easy-layer commands</a>.</li>
</ul>
`
});

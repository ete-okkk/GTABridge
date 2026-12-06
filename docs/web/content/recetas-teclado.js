GTABridgeDocs.page({
  id: 'recetas-teclado',
  group: 'recetas',
  title: 'Esqueleto de plugin + teclado',
  order: 5,
  summary: 'La plantilla mínima de un plugin VC con tick y detección de teclas sin repetición.',
  tags: ['receta', 'snippet', 'plugin', 'plantilla', 'tick', 'teclado', 'vcplugin', 'keys'],
  body: `
<h1>Esqueleto de plugin + teclado</h1>
<p class="lead">La plantilla mínima: hereda de <code>VCPlugin</code>, suscríbete al tick y detecta
teclas sin repetición.</p>

<h2>Plugin mínimo</h2>
${Docs.csharp`
using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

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
        {
            CPed ped = CPed.FindPlayerPed();
            Console.WriteLine("vida = " + ped.Health);
        }
    }
}
`}

<div class="callout info">
<span class="callout-title">Dos formas válidas</span>
<p>Arriba está el <b>estilo clásico</b>: hereda de <code>VCPlugin</code> y se suscribe a
<code>GameTicking</code>. Para mods nuevos se recomienda el estilo del
<a href="#/tutorial-plugin">tutorial</a>: <code>VCPlugin, IPlugin</code> con
<code>OnTick</code>/<code>OnDraw</code>/<code>Shutdown</code>, que el loader llama sin que tengas
que enganchar nada. No mezcles las dos en la misma clase. <code>PluginInfo.Id</code> es opcional:
si falta, se usa el nombre de la clase.</p>
</div>

<h2>Reglas de las teclas</h2>
<table>
  <thead><tr><th>Tecla</th><th>Uso típico</th></tr></thead>
  <tbody>
    <tr><td>F1 / F2 / F3</td><td><b>Reservadas al replay</b> de VC. NO enganchar: congela el juego.</td></tr>
    <tr><td>F4–F12</td><td>Libres para tu mod. El SDK no reserva teclas en una instalación normal.</td></tr>
  </tbody>
</table>
<div class="callout tip">
  <span class="callout-title">Reserva una tecla por mod</span>
  Si dos plugins usan la misma tecla, ambos reaccionan. Documenta la tuya.
</div>

<h2>Un toggle (mostrar/ocultar)</h2>
${Docs.csharp`
private bool _visible;

private void OnTick()
{
    if (IsKeyJustPressed(Keys.F5))
        _visible = !_visible;
}
`}

<h2>Un ciclo de opciones</h2>
${Docs.csharp`
private int _option;

private void OnTick()
{
    if (IsKeyJustPressed(Keys.F12))
        _option = (_option + 1) % 4;

    if (IsKeyJustPressed(Keys.F4))
        Execute(_option);
}
`}

<h2>Registrar el proyecto</h2>
<ol>
  <li>Crea un proyecto <b>independiente</b> que salga como <code>X.net.dll</code>.</li>
  <li>Referencia <code>GTABridge.dll</code>.</li>
  <li>Configura el post-build para copiar el <code>.dll</code> (y <code>GTABridge.dll</code>) a la carpeta del juego.</li>
</ol>
<div class="callout danger">
  <span class="callout-title">Copia siempre GTABridge.dll junto al plugin</span>
  Un <code>GTABridge.dll</code> viejo + plugin nuevo = <code>MissingMethodException</code> en el ctor
  y el plugin no se carga.
</div>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/quickstart"><h3>Quickstart →</h3><p>Compilar y desplegar.</p></a>
  <a class="card" href="#/ref-input"><h3>Input →</h3><p>CPad, mando, teclado.</p></a>
  <a class="card" href="#/guia-eventos"><h3>Eventos →</h3><p>Draw, DrawHud, Keyboard…</p></a>
</div>
`
});

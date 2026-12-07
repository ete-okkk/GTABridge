# GTABridge — Documentación web

Web de documentación **estática** (HTML/CSS/JS puro, sin framework ni dependencias). La web
publicada tiene **una URL por página**, con el contenido ya renderizado en el HTML, y una versión
**Markdown en la misma ruta** para agentes y lectores que no ejecutan JavaScript. También las
fuentes van dentro de la carpeta (`assets/fonts/`), así que no hace falta conexión ni CDN.

## Publicación

Cada push a `master` publica esta carpeta en **GitHub Pages** (`.github/workflows/pages.yml`), que
regenera antes la referencia API y todas las páginas estáticas desde el código C# y las fuentes de
`content/`.

- URL: `https://ete-okkk.github.io/GTABridge/`
- Requisito: Pages habilitado con **Source: GitHub Actions** (Settings → Pages). En un repo público
  está disponible en el plan gratuito; el workflow se salta solo si el repo volviera a ser privado.

## Abrir en local

```powershell
node docs/web/tools/gen-api.js       # crea content/api-data.js y api.json (si cambió el SDK)
node docs/web/tools/build-static.js  # crea index.html, <id>/index.html, .md, llms*.txt, sitemap…
```

Después, doble clic en `index.html` (o arrástralo a un navegador) o abre cualquier
`<id>/index.html`. No necesita servidor: los enlaces y los assets son relativos. Sin el primer paso
la web funciona, pero la referencia API muestra un aviso en lugar de las clases.

> `build-static.js` llama antes a `gen-text.js`, así que un solo comando construye HTML, Markdown,
> `llms*.txt`, `sitemap.xml` y `robots.txt`. `index.html` es **generado**: no lo edites a mano; la
> plantilla es [`tools/shell.html`](tools/shell.html).

## Inglés (`/en/`)

Cada página tiene una gemela en `content/en/` con el mismo `id`, `group` y `order`. La traducción
de la referencia API vive en `i18n/api.en.json` y la de las guías internas en `docs/en/`. El detalle
del flujo, el glosario y el formato de la API están en [`i18n/README.md`](i18n/README.md).

```powershell
node docs\web\tools\check-i18n.js           # cobertura: avisa
node docs\web\tools\check-i18n.js --strict  # falla si falta algo (meta de la fase C)
```

## Estructura

```
docs/web/
├── index.html                 <- GENERADO: portada estática (plantilla: tools/shell.html)
├── en/                        <- GENERADO: la versión inglesa (mismas rutas que la raíz)
├── <id>/index.html            <- GENERADO: una página por ruta (quickstart/, gotchas/…)
├── <id>.md                    <- GENERADO: la misma página en Markdown
├── content/                   <- FUENTE: una página por fichero (español)
├── content/en/                <- FUENTE: las gemelas inglesas
├── i18n/api.en.json           <- FUENTE: traducción de la referencia API
├── api/
│   ├── index.html             <- GENERADO: índice de la referencia API
│   ├── index.md
│   └── <Tipo>/index.html      <- GENERADO: una página por tipo
│   └── <Tipo>.md
├── docs/<fichero>.md          <- GENERADO: copia de docs/*.md (guías internas)
├── llms.txt                   <- GENERADO: mapa para agentes (convención llms.txt)
├── llms-core.txt              <- GENERADO: lo esencial en una sola lectura corta
├── llms-pegado.txt            <- GENERADO: autocontenido para pegar en un chat (17 KB)
├── llms-full.txt              <- GENERADO: toda la guía junta (para agentes con fichero)
├── sitemap.xml                <- GENERADO
├── robots.txt                 <- GENERADO
├── assets/
│   ├── css/
│   │   ├── style.css          <- tema: variables, tipografía y componentes
│   │   └── fonts.css          <- @font-face de las fuentes autoalojadas
│   ├── fonts/                 <- .woff2 (subconjunto latin) + licencias OFL
│   └── js/
│       ├── core.js            <- registro de páginas + helpers (Docs.code, Docs.csharp…)
│       ├── highlight.js       <- resaltado de C# (tokenizador propio)
│       ├── api.js             <- renderiza la referencia API (una página por clase)
│       └── app.js             <- navegación, búsqueda, copiar código e hidratación estática
├── content/
│   ├── api-data.js            <- GENERADO en CI/local (gitignored; no editar a mano)
│   └── *.js                   <- una página de contenido por fichero
├── api.json                   <- instantánea de la API (commiteada; la CI comprueba que está al día)
└── tools/
    ├── shell.html             <- plantilla del layout (cabecera, nav, scripts)
    ├── gen-api.js             <- genera content/api-data.js y api.json desde el código C#
    ├── gen-text.js            <- genera .md, llms*.txt y copia de docs/*.md
    └── build-static.js        <- genera <id>/index.html, sitemap.xml y robots.txt; llama a gen-text
```

Los ficheros marcados **GENERADO** no se commitean (ver `.gitignore`), salvo `index.html` y
`api.json`: el primero para que un clon recién bajado se pueda abrir sin construir; el segundo es la
instantánea que valida la CI.

## Cómo se lee la documentación

La web publicada no es una SPA: cada página tiene su URL y su HTML. Las rutas son estables:

| Recurso | URL |
|---|---|
| Portada | `/` |
| Una página | `/quickstart/`, `/gotchas/`, `/guia-hooks/`… |
| Un tipo de la API | `/api/CFont/`, `/api/CVehicle/`… |
| Índice de la API | `/api/` |
| La misma página en Markdown | `/quickstart.md`, `/api/CFont.md`, `/api/index.md`, `/index.md` |
| Mapa para agentes | `/llms.txt` |
| Lo esencial en una lectura | `/llms-core.txt` |
| Para pegar en un chat sin navegación | `/llms-pegado.txt` |
| Toda la guía junta | `/llms-full.txt` |
| Guías internas del repo | `/docs/arquitectura.md`, `/docs/comandos-vc.md`… |
| Sitemap | `/sitemap.xml` |

Cada HTML incluye:

- `<link rel="alternate" type="text/markdown" href="...">`, para que un agente descubra la versión
  Markdown sin adivinarla.
- Una directiva oculta (`<a class="sr-only">`) al principio del `body` que apunta a `llms.txt`.
- El contenido dentro de `<main>` antes que la barra lateral en el DOM; el CSS devuelve la barra a
  la izquierda con `order`. Así el artículo aparece al principio cuando se convierte a texto.

Cada `.md` empieza con una línea que enlaza al índice y a la versión HTML, y todos los enlaces
internos son absolutos (`https://ete-okkk.github.io/GTABridge/...`), de modo que un agente puede
seguirlos sin conocer la ruta del fichero.

## Presupuesto y partición

`llms.txt` es un **mapa**, no un volcado: enlaza las páginas y los 446 tipos de la API, y se queda
por debajo de 50.000 caracteres. `llms-core.txt` es la única lectura corta (~12 KB): qué es, las
reglas duras y un par de recetas.

Las páginas se parten solo si superan **50.000 caracteres** (el umbral que usa
[AFDocs](https://afdocs.dev) para documentación que consumen agentes). Las páginas normales caben
enteras; solo las guías enormes (`gameplay-implementacion`, `comandos-vc`, `cobertura-vc`) y unos
pocos tipos de la API se dividen en `<id>-2.md`, etc. El generador corta entre secciones, nunca
dentro de un bloque de código, y repite la cabecera de las tablas.

`llms-full.txt` (~136 KB) es para agentes con acceso al fichero (Cursor, Claude Code, un checkout).
El lector de URL de un chat suele cortar mucho antes: para ese caso están `llms-pegado.txt` (17 KB,
autocontenido: esqueleto, trampas de nombres y firmas de los tipos que se usan), `llms-core.txt` y
las páginas sueltas. `llms-pegado.txt` es además la respuesta cuando el chat rechaza los `.md`
(GitHub Pages los sirve como `text/markdown`) o agota su límite de peticiones: se pega entero.

**Límite conocido:** unos pocos tipos con cientos de miembros (`GxtKey`, `Ped`, `Player`,
`ScriptCommands`) generan una página HTML muy grande (hasta ~1 MB). Su Markdown sí se parte a
50 KB. El siguiente paso, si molesta, es paginar también el HTML de esos tipos; no afecta al resto
de la documentación.

## Referencia API (por clase)

La referencia de clases se **genera desde el código fuente** del SDK. Cada clase, struct y enum
tiene su propia página (métodos, propiedades, campos, eventos, firmas, parámetros y valores de
enum), más un índice con filtro.

Regenerar tras cambiar el SDK:

```powershell
node docs/web/tools/gen-api.js
```

El generador lee `GTABridge/Base`, `GTABridge/ViceCity` y `GTABridge/Generated/ViceCity`, fusiona
las clases `partial` y emite:

- `content/api-data.js` — datos para la web (generado, no se commitea).
- `api.json` — el mismo contenido en JSON puro, para herramientas e IA. **Sí se commitea**: es la
  instantánea contra la que la CI verifica que la API está al día.

Los dos se escriben siempre con `\n` (ver `.gitattributes`). Cada miembro incluye su
**descripción** (de los comentarios XML del código o generada automáticamente a partir del nombre,
tipo y parámetros), la **dirección nativa** (`nativo 0x…`) y, en propiedades/campos, el **offset**
(`offset 0x…`). Las páginas de clase también listan los **miembros heredados** (con enlace a la
clase base) y enlaces "Ver también".

### Buscar

La búsqueda de la barra superior indexa **páginas** y **miembros de clase**: escribir `CFont` lleva
a la clase, y `PrintString` (o `CFont.PrintString`) lleva directamente al método dentro de la página.

## Cómo añadir una página de contenido

1. Crea `content/mi-pagina.js`:

   ```js
   GTABridgeDocs.page({
     id: 'mi-pagina',          // aparece en la URL: /mi-pagina/ y /mi-pagina.md
     group: 'recetas',         // uno de Docs.groups (en core.js)
     title: 'Mi página',
     order: 10,                // orden dentro del grupo
     summary: 'Resumen corto.',
     tags: ['palabra', 'clave'],
     body: `
       <h1>Mi página</h1>
       <p>Texto…</p>
       ${Docs.csharp`
   var x = 1;
   `}
     `
   });
   ```

2. Añade su `<script src="{{REL}}content/mi-pagina.js"></script>` en
   [`tools/shell.html`](tools/shell.html) (no en `index.html`, que es generado).
3. Ejecuta `node docs/web/tools/build-static.js`.

Los bloques de código se escriben con `Docs.csharp`, `Docs.bash`, `Docs.text` o `Docs.xml`
(plantillas con `String.raw`: las barras invertidas y comillas no se escapan). Callouts con
`Docs.callout('tip'|'info'|'warn'|'danger', 'Título', 'html')`.

Las tablas se escriben como HTML normal (`<table>`): `app.js` las envuelve en `.table-scroll`, que
pone el borde y añade scroll horizontal cuando no caben, sin romper el ancho en escritorio.

## Tema y tipografía

Estilo «manual de taller»: fondo pizarra azul-verdosa, texto hueso y un solo acento ámbar
(`#d9a24b`). Las cajas son planas, de esquinas rectas y separadas por líneas de 1 px; no hay sombras
ni degradados. El color no decora: marca enlaces, la sección activa y los avisos.

- **Títulos:** Newsreader (serif de editorial).
- **Texto:** IBM Plex Sans.
- **Código, etiquetas y datos:** IBM Plex Mono.

Las tres fuentes están **autoalojadas** en `assets/fonts/` (subconjunto latin, `woff2`, unos 150 KB) y
se declaran en `assets/css/fonts.css`; la web no pide nada a terceros. Si cambias de familia,
sustituye los `.woff2`, actualiza el CSS y conserva las licencias OFL (ver
[`assets/fonts/README.md`](assets/fonts/README.md)).

Todo lo que hay que tocar vive en `:root` dentro de `style.css`: `--bg`, `--panel`, `--border`,
`--text`, `--accent` y las familias `--serif`, `--sans`, `--mono`.

## Atajos

- `/` — enfoca la búsqueda.
- `Esc` — cierra la búsqueda.
- El botón **Copiar** aparece al pasar el ratón por un bloque de código.

## Portada y orden de páginas

La portada es la página `home` (`content/home.js`). El id se declara en `core.js` como
`Docs.homeId`; si la página no existe, `app.js` cae a la primera registrada. Para cambiar la
portada, edita `home.js` o apunta `Docs.homeId` a otro id.

## Nota sobre GitHub Pages

GitHub Pages sirve `.md` con `text/markdown`, así que las URLs `.md` funcionan tal cual. Lo que **no**
puede hacer un hosting estático es negociar `Accept: text/markdown` sobre la URL HTML ni devolver
redirecciones/404 personalizados. Si algún día se necesita, hay que poner Cloudflare Pages o Netlify
delante con una Function; no es un problema del generador.

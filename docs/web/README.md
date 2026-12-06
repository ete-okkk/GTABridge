# GTABridge — Documentación web

Web de documentación **estática** (HTML/CSS/JS puro, sin dependencias ni paso de build). Se abre con
doble clic y funciona **offline**, salvo la referencia API hasta que se genera. También las fuentes
van dentro de la carpeta (`assets/fonts/`), así que no hace falta conexión ni CDN.

## Publicación

Cada push a `master` publica esta carpeta en **GitHub Pages** (`.github/workflows/pages.yml`), que
regenera antes `content/api-data.js` desde el código C# y el espejo en texto (`llms.txt`,
`llms-full.txt`, `md/`). Eso permite seguir editando estilos y páginas sin tocar el workflow: el
siguiente push reconstruye el sitio.

- URL: `https://ete-okkk.github.io/GTABridge/`
- Requisito: Pages habilitado con **Source: GitHub Actions** (Settings → Pages). En un repo público
  está disponible en el plan gratuito; el workflow se salta solo si el repo volviera a ser privado.

## Abrir en local

```powershell
node docs/web/tools/gen-api.js     # crea content/api-data.js (no se commitea)
```

Después, doble clic en `index.html` (o arrástralo a un navegador). No necesita servidor. Sin el
paso anterior la web funciona, pero el grupo **Referencia API** muestra un aviso en lugar de las
clases.

## Estructura

```
docs/web/
├── index.html                 <- shell; aquí se registran los <script> de cada página
├── assets/
│   ├── css/
│   │   ├── style.css          <- tema: variables, tipografía y componentes
│   │   └── fonts.css          <- @font-face de las fuentes autoalojadas
│   ├── fonts/                 <- .woff2 (subconjunto latin) + licencias OFL
│   └── js/
│       ├── core.js            <- registro de páginas + helpers (Docs.code, Docs.csharp...)
│       ├── highlight.js       <- resaltado de C# (tokenizador propio)
│       ├── api.js             <- renderiza la referencia API (una página por clase)
│       └── app.js             <- navegación, router por hash, búsqueda, copiar código
├── content/
│   ├── api-data.js            <- GENERADO en CI/local (gitignored; no editar a mano)
│   └── *.js                   <- una página de contenido por fichero
├── llms.txt                   <- GENERADO: índice para IA (gitignored)
├── llms-core.txt              <- GENERADO: lo esencial, una sola lectura (gitignored)
├── llms-full.txt              <- GENERADO: toda la guía en un fichero (gitignored)
├── md/                        <- GENERADO: espejo en Markdown (gitignored)
├── api.json                   <- instantánea de la API (commiteada; la CI comprueba que está al día)
└── tools/
    ├── gen-api.js             <- genera content/api-data.js y api.json desde el código C#
    └── gen-text.js            <- genera llms.txt, llms-full.txt y md/ (lectores sin JS)
```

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

## Documentación en texto (sin JavaScript)

La web es una SPA con rutas por hash (`#/quickstart`): un lector que no ejecuta JavaScript recibe
el shell vacío. Para que la documentación se pueda leer con `curl`, desde un crawler o desde un
chatbot (ChatGPT, Gemini…), `tools/gen-text.js` genera un **espejo en texto** con las mismas
fuentes:

```
node docs/web/tools/gen-text.js
```

Salidas (no se commitean; las reconstruye la CI antes de publicar):

| Salida | Tamaño | Para qué |
|---|---|---|
| `llms.txt` | ~10 KB | Índice con enlaces absolutos y el tamaño de cada página (convención [llms.txt](https://llmstxt.org)). |
| `llms-core.txt` | ~12 KB | Lo esencial en una sola lectura (esqueleto de plugin, reglas duras y recetas), para un chat que solo puede leer una URL. |
| `llms-full.txt` | ~136 KB | Toda la guía en un fichero, para agentes con acceso al fichero (Cursor, Claude Code). Un lector de URL lo cortará. |
| `md/<id>.md` | 2–11 KB | Una página por tema, una por cada `content/*.js`. |
| `md/api-index.md` | ~7 KB | Los 446 tipos, solo nombres. |
| `md/api/<Tipo>.md` | 1–12 KB | Un tipo por fichero, con firmas, parámetros y offsets. |
| `md/docs/*.md` | 1–12 KB | Copia de `docs/*.md` (las guías internas del repositorio), partida si pasa del presupuesto. |

Un lector de URL no se traga el fichero entero: corta por su cuenta. Medido con Gemini (2026-12)
sobre `llms-full.txt`, entregó **13.472 caracteres** y paró en la tercera página, así que "toda la
documentación en una URL" no sirve para un chat. El generador trabaja con un presupuesto de
**12 KB por lectura** (`FETCH_BUDGET`): `llms-core.txt` se dimensiona con él y lo que lo pasa se
parte en `<id>.md`, `<id>-2.md`… Solo se corta entre secciones, nunca dentro de un bloque de
código, y las tablas se reparten repitiendo la cabecera. Los tipos de la API que se parten se
listan en `llms.txt`. Las páginas de `llms-core.txt` se eligen en `CORE_PAGES`.

La lista de páginas se lee de los `<script src="content/…">` de `index.html`: si añades una página
allí, aparece también aquí sin tocar el generador. Los enlaces `#/id` se reescriben a
`md/id.md`, y los `#/Tipo` de la API a `md/api/Tipo.md`.

Cada página de la web muestra al final un enlace **«Ver esta página como Markdown»** que apunta a
ese espejo.

La raíz pública de los enlaces absolutos se puede cambiar con `GTABRIDGE_DOCS_BASE` (por ejemplo,
si el sitio se aloja en otro dominio).

## Referencia API (por clase)

La referencia de clases se **genera desde el código fuente** del SDK. Cada clase, struct y enum
tiene su propia página (métodos, propiedades, campos, eventos, firmas, parámetros y valores de
enum), más un índice con filtro.

Regenerar tras cambiar el SDK:

```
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
     id: 'mi-pagina',          // aparece en la URL: index.html#/mi-pagina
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

2. Añade su `<script src="content/mi-pagina.js"></script>` en `index.html`.

Los bloques de código se escriben con `Docs.csharp`, `Docs.bash`, `Docs.text` o `Docs.xml`
(plantillas con `String.raw`: las barras invertidas y comillas no se escapan). Callouts con
`Docs.callout('tip'|'info'|'warn'|'danger', 'Título', 'html')`.

Las tablas se escriben como HTML normal (`<table>`): `app.js` las envuelve en `.table-scroll`, que
pone el borde y añade scroll horizontal cuando no caben, sin romper el ancho en escritorio.

## Atajos

- `/` — enfoca la búsqueda.
- `Esc` — cierra la búsqueda.
- El botón **Copiar** aparece al pasar el ratón por un bloque de código.

## Portada y orden de páginas

La URL sin hash muestra la página `home` (`content/home.js`), que es la presentación de la
documentación. El id se declara en `core.js` como `Docs.homeId`; si la página no existe, `app.js`
cae a la primera registrada. Para cambiar la portada, edita `home.js` o apunta `Docs.homeId` a otro
id.

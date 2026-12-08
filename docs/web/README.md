# GTABridge — Web documentation

**Static** documentation site (pure HTML/CSS/JS, no framework or dependencies). The published site
has **one URL per page**, with the content already rendered in the HTML, and a **Markdown version
at the same path** for agents and readers that do not run JavaScript. The fonts also live inside
the folder (`assets/fonts/`), so neither a connection nor a CDN is needed.

## Publishing

Every push to `master` publishes this folder to **GitHub Pages**
(`.github/workflows/pages.yml`), which first regenerates the API reference and all the static pages
from the C# code and the sources in `content/`.

- URL: `https://ete-okkk.github.io/GTABridge/`
- Requirement: Pages enabled with **Source: GitHub Actions** (Settings → Pages). In a public repo
  it is available on the free plan; the workflow skips itself if the repo ever becomes private
  again.

## Open locally

```powershell
node docs/web/tools/gen-api.js       # writes content/api-data.js and api.json (if the SDK changed)
node docs/web/tools/build-static.js  # writes index.html, <id>/index.html, .md, llms*.txt, sitemap…
```

After that, double-click `index.html` (or drag it into a browser) or open any
`<id>/index.html`. It does not need a server: links and assets are relative. Without the first
step the site works, but the API reference shows a notice instead of the classes.

> `build-static.js` calls `gen-text.js` first, so a single command builds HTML, Markdown,
> `llms*.txt`, `sitemap.xml` and `robots.txt`. `index.html` is **generated**: do not edit it by
> hand; the template is [`tools/shell.html`](tools/shell.html).

## English (`/en/`)

Each page has a twin in `content/en/` with the same `id`, `group` and `order`. The code is now
documented in English, so `api.en.json` is generated from the `///` comments; the Spanish API
reference is preserved by the `i18n/api.es.json` overlay, and the internal guides live in
`docs/en/`. The details of the flow, the glossary and the API format are in
[`i18n/README.md`](i18n/README.md).

```powershell
node docs\web\tools\check-i18n.js           # coverage: warns
node docs\web\tools\check-i18n.js --strict  # fails if anything is missing
```

## Structure

```
docs/web/
├── index.html                 <- GENERATED: static home (template: tools/shell.html)
├── en/                        <- GENERATED: the English version (same routes as the root)
├── <id>/index.html            <- GENERATED: one page per route (quickstart/, gotchas/…)
├── <id>.md                    <- GENERATED: the same page in Markdown
├── content/                   <- SOURCE: one page per file (Spanish)
├── content/en/                <- SOURCE: the English twins
├── i18n/api.es.json           <- SOURCE: Spanish API reference overlay (served at `/`)
├── api/
│   ├── index.html             <- GENERATED: API reference index
│   ├── index.md
│   └── <Type>/index.html      <- GENERATED: one page per type
│   └── <Type>.md
├── docs/<file>.md             <- GENERATED: copy of docs/*.md (internal guides)
├── llms.txt                   <- GENERATED: map for agents (llms.txt convention)
├── llms-core.txt              <- GENERATED: the essentials in one short read
├── llms-pegado.txt            <- GENERATED: self-contained, to paste into a chat (17 KB)
├── llms-full.txt              <- GENERATED: the whole guide together (for agents with file access)
├── sitemap.xml                <- GENERATED
├── robots.txt                 <- GENERATED
├── assets/
│   ├── css/
│   │   ├── style.css          <- theme: variables, typography and components
│   │   └── fonts.css          <- @font-face for the self-hosted fonts
│   ├── fonts/                 <- .woff2 (latin subset) + OFL licences
│   └── js/
│       ├── core.js            <- page registry + helpers (Docs.code, Docs.csharp…)
│       ├── highlight.js       <- C# highlighting (own tokenizer)
│       ├── api.js             <- renders the API reference (one page per class)
│       └── app.js             <- navigation, search, copy code and static hydration
├── content/
│   ├── api-data.js            <- GENERATED in CI/local (gitignored; do not edit by hand)
│   └── *.js                   <- one content page per file
├── api.json                   <- API snapshot (committed; CI checks it is up to date)
├── api.en.json                <- English API snapshot (committed; CI checks it is up to date)
└── tools/
    ├── shell.html             <- layout template (header, nav, scripts)
    ├── gen-api.js             <- generates content/api-data.js, api.json and api.en.json from the C# code
    ├── gen-text.js            <- generates .md, llms*.txt and the docs/*.md copy
    └── build-static.js        <- generates <id>/index.html, sitemap.xml and robots.txt; calls gen-text
```

Files marked **GENERATED** are not committed (see `.gitignore`), except `index.html` and
`api.json`: the first so that a freshly cloned repo can be opened without building; the second is
the snapshot that CI validates.

## How the documentation is read

The published site is not a SPA: each page has its own URL and its own HTML. The routes are stable:

| Resource | URL |
|---|---|
| Home | `/` |
| A page | `/quickstart/`, `/gotchas/`, `/guia-hooks/`… |
| An API type | `/api/CFont/`, `/api/CVehicle/`… |
| API index | `/api/` |
| The same page in Markdown | `/quickstart.md`, `/api/CFont.md`, `/api/index.md`, `/index.md` |
| Map for agents | `/llms.txt` |
| The essentials in one read | `/llms-core.txt` |
| To paste into a chat without navigation | `/llms-pegado.txt` |
| The whole guide together | `/llms-full.txt` |
| Internal guides of the repo | `/docs/arquitectura.md`, `/docs/comandos-vc.md`… |
| Sitemap | `/sitemap.xml` |

Each HTML file includes:

- `<link rel="alternate" type="text/markdown" href="...">`, so that an agent discovers the
  Markdown version without guessing it.
- A hidden directive (`<a class="sr-only">`) at the top of the `body` that points to `llms.txt`.
- The content inside `<main>` before the sidebar in the DOM; the CSS moves the sidebar back to
  the left with `order`. That way the article appears first when converted to text.

Each `.md` starts with a line that links to the index and to the HTML version, and all internal
links are absolute (`https://ete-okkk.github.io/GTABridge/...`), so an agent can follow them
without knowing the file path.

## Budget and splitting

`llms.txt` is a **map**, not a dump: it links the pages and the 449 types of the API, and stays
under 50,000 characters. `llms-core.txt` is the only short read (~12 KB): what this is, the hard
rules and a couple of recipes.

Pages are split only when they exceed **50,000 characters** (the threshold
[AFDocs](https://afdocs.dev) uses for documentation consumed by agents). Normal pages fit whole;
only the huge guides (`gameplay-implementacion`, `comandos-vc`, `cobertura-vc`) and a few API
types are split into `<id>-2.md`, etc. The generator cuts between sections, never inside a code
block, and repeats the table headers.

`llms-full.txt` (~136 KB) is for agents with file access (Cursor, Claude Code, a checkout). A
chat's URL reader usually cuts off much earlier: for that case there are `llms-pegado.txt` (17 KB,
self-contained: skeleton, naming traps and signatures of the types that are used), `llms-core.txt`
and the individual pages. `llms-pegado.txt` is also the answer when the chat rejects `.md` files
(GitHub Pages serves them as `text/markdown`) or exhausts its request limit: you paste it whole.

**Known limit:** a few types with hundreds of members (`GxtKey`, `Ped`, `Player`,
`ScriptCommands`) generate a very large HTML page (up to ~1 MB). Their Markdown is split at
50 KB. The next step, if it becomes a problem, is to paginate the HTML of those types too; it does
not affect the rest of the documentation.

## API reference (per class)

The class reference is **generated from the SDK source code**. Each class, struct and enum has its
own page (methods, properties, fields, events, signatures, parameters and enum values), plus an
index with a filter.

Regenerate after changing the SDK:

```powershell
node docs/web/tools/gen-api.js
```

The generator reads `GTABridge/Base`, `GTABridge/ViceCity` and `GTABridge/Generated/ViceCity`,
merges the `partial` classes and emits:

- `content/api-data.js` — data for the site (generated, not committed).
- `api.json` — the same content in pure JSON, for tools and AI. **It is committed**: it is the
  snapshot against which CI verifies that the API is up to date.

Both are always written with `\n` (see `.gitattributes`). Each member includes its
**description** (from the XML comments in the code or generated automatically from the name, type
and parameters), the **native address** (`nativo 0x…`) and, in properties/fields, the **offset**
(`offset 0x…`). Class pages also list the **inherited members** (with a link to the base class)
and "See also" links.

### Search

The top-bar search indexes **pages** and **class members**: typing `CFont` takes you to the class,
and `PrintString` (or `CFont.PrintString`) takes you straight to the method inside the page.

## How to add a content page

1. Create `content/mi-pagina.js`:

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

2. Add its `<script src="{{REL}}content/mi-pagina.js"></script>` in
   [`tools/shell.html`](tools/shell.html) (not in `index.html`, which is generated).
3. Run `node docs/web/tools/build-static.js`.

Code blocks are written with `Docs.csharp`, `Docs.bash`, `Docs.text` or `Docs.xml` (templates with
`String.raw`: backslashes and quotes are not escaped). Callouts with
`Docs.callout('tip'|'info'|'warn'|'danger', 'Título', 'html')`.

Tables are written as normal HTML (`<table>`): `app.js` wraps them in `.table-scroll`, which adds
the border and horizontal scroll when they do not fit, without breaking the width on desktop.

## Theme and typography

"Workshop manual" style: a blue-green chalkboard background, bone text and a single amber accent
(`#d9a24b`). Boxes are flat, with square corners and separated by 1 px lines; there are no shadows
or gradients. Color does not decorate: it marks links, the active section and warnings.

- **Headings:** Newsreader (editorial serif).
- **Text:** IBM Plex Sans.
- **Code, labels and data:** IBM Plex Mono.

All three fonts are **self-hosted** in `assets/fonts/` (latin subset, `woff2`, about 150 KB) and
are declared in `assets/css/fonts.css`; the site requests nothing from third parties. If you change
family, replace the `.woff2` files, update the CSS and keep the OFL licenses (see
[`assets/fonts/README.md`](assets/fonts/README.md)).

Everything you need to touch lives in `:root` inside `style.css`: `--bg`, `--panel`, `--border`,
`--text`, `--accent` and the `--serif`, `--sans`, `--mono` families.

## Shortcuts

- `/` — focuses the search.
- `Esc` — closes the search.
- The **Copy** button appears when you hover over a code block.

## Home page and page order

The home page is the `home` page (`content/home.js`). The id is declared in `core.js` as
`Docs.homeId`; if the page does not exist, `app.js` falls back to the first registered one. To
change the home page, edit `home.js` or point `Docs.homeId` at another id.

## Note about GitHub Pages

GitHub Pages serves `.md` as `text/markdown`, so the `.md` URLs work as they are. What a **static
host cannot** do is negotiate `Accept: text/markdown` on the HTML URL or return custom redirects or
404s. If that is ever needed, you have to put Cloudflare Pages or Netlify in front with a Function;
it is not a problem with the generator.

# GTABridge — Documentación web

Web de documentación **estática** (HTML/CSS/JS puro, sin dependencias ni paso de build). Se abre con
doble clic y funciona **offline**, salvo la referencia API hasta que se genera.

## Publicación

Cada push a `master` publica esta carpeta en **GitHub Pages** (`.github/workflows/pages.yml`), que
regenera antes `content/api-data.js` desde el código C#. Eso permite seguir editando estilos y
páginas sin tocar el workflow: el siguiente push reconstruye el sitio.

- URL: `https://ete-okkk.github.io/GTABridge/`
- Requisito: Pages habilitado con **Source: GitHub Actions** (Settings → Pages). GitHub Pages no
  está disponible para repositorios **privados** en el plan gratuito, así que el workflow se salta
  mientras el repo sea privado y se activa solo cuando sea público.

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
│   ├── css/style.css          <- tema oscuro (acentos rosa/cian)
│   └── js/
│       ├── core.js            <- registro de páginas + helpers (Docs.code, Docs.csharp...)
│       ├── highlight.js       <- resaltado de C# (tokenizador propio)
│       ├── api.js             <- renderiza la referencia API (una página por clase)
│       └── app.js             <- navegación, router por hash, búsqueda, copiar código
├── content/
│   ├── api-data.js            <- GENERADO en CI/local (gitignored; no editar a mano)
│   └── *.js                   <- una página de contenido por fichero
├── api.json                   <- instantánea de la API (commiteada; la CI comprueba que está al día)
└── tools/
    └── gen-api.js             <- genera content/api-data.js y api.json desde el código C#
```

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

## Atajos

- `/` — enfoca la búsqueda.
- `Esc` — cierra la búsqueda.
- El botón **Copiar** aparece al pasar el ratón por un bloque de código.

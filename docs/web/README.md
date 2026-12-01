# GTASDK.NET — Documentación local

Web de documentación **estática** (HTML/CSS/JS puro, sin dependencias ni paso de build).
Se abre con doble clic y funciona **offline**.

## Abrir

Doble clic en `index.html` (o arrástralo a un navegador). No necesita servidor.

## Estructura

```
docs/web/
├── index.html                 <- shell; aquí se registran los <script> de cada página
├── assets/
│   ├── css/style.css          <- tema oscuro (acentos rosa/cian)
│   └── js/
│       ├── core.js            <- registro de páginas + helpers (Docs.code, Docs.csharp...)
│       ├── highlight.js       <- resaltado de C# (tokenizador propio)
│       └── app.js             <- navegación, router por hash, búsqueda, copiar código
└── content/
    ├── *.js                   <- una página por fichero
```

## Cómo añadir una página

1. Crea `content/mi-pagina.js`:

   ```js
   GTASDKDocs.page({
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

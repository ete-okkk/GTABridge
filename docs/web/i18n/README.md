# Traducción al inglés (i18n)

La web publica dos árboles con el mismo contenido:

- `/` — español (`docs/web/content/*.js`).
- `/en/` — inglés (`docs/web/content/en/*.js`).

Cada página tiene su gemela con el **mismo `id`**, `group` y `order`. Los `id`
de página y los anclas (`id="..."`) no se traducen: son la clave de los enlaces
cruzados (`#/id@ancla`).

## Añadir o traducir una página

1. Copia `content/<id>.js` a `content/en/<id>.js`.
2. Traduce `title`, `summary`, `tags`, el HTML de `body` y los comentarios de
   los bloques de código. No toques identificadores, rutas, opcodes,
   direcciones, clases ni nombres de API.
3. Añade `lang: 'en'` al objeto de `GTABridgeDocs.page`.
4. Añade el `<script>` en el bloque `<!-- lang:en -->` de
   [`tools/shell.html`](../tools/shell.html).
5. Ejecuta:

   ```powershell
   node docs/web/tools/gen-api.js
   node docs/web/tools/build-static.js
   node docs/web/tools/check-i18n.js
   ```

   El chequeo compara los ids, los anclas y los enlaces internos. Sin
   `--strict` avisa; con `--strict` falla (es el objetivo de la fase C).

## Referencia API

La referencia sale de los comentarios `///` del C# (`gen-api.js`) y de
`descriptions.json` (comandos de `GTABridge.Gameplay`). El español es la
fuente y el inglés se superpone desde [`api.en.json`](api.en.json):

```json
{
  "types": {
    "CVehicle": { "summary": "...", "remarks": "..." }
  },
  "members": {
    "CVehicle|public void SetColors(int, int);": {
      "summary": "...",
      "returns": "...",
      "params": { "primary": "...", "secondary": "..." }
    }
  }
}
```

- Las claves de `members` son `id|firma` y las genera `gen-api.js`; no las
  escribas a mano. Usa [`api.en.template.json`](api.en.template.json) como
  lista de trabajo: contiene solo lo que está escrito a mano y aún no tiene
  traducción.
- Los parámetros que se repiten mucho se traducen una sola vez en
  [`api.en.params.json`](api.en.params.json), un diccionario `texto español →
  texto inglés`. `gen-api.js` lo aplica a todos los miembros. Para regenerar la
  lista de pendientes:

  ```powershell
  node docs/web/tools/extract-params-i18n.js   # crea i18n/params.todo.json
  # traducir params.todo.json a api.en.params.json
  ```

- Los retornos y valores que se repiten se traducen igual en
  `api.en.returns.json`:

  ```powershell
  node docs/web/tools/extract-returns-i18n.js  # crea i18n/returns.todo.json
  # traducir returns.todo.json a api.en.returns.json
  ```

- Lo que genera el SDK automáticamente (campos, propiedades y parámetros con
  nombre descriptivo) se traduce en el generador y no necesita entrada aquí.
- Lo que falte se queda en español con la etiqueta `ES` y cuenta en
  `api.en.json → translation`.

Regenerar la plantilla y repartirla para traducir en paralelo:

```powershell
node docs/web/tools/gen-api.js --template
node docs/web/tools/split-api-i18n.js 6     # parts/api-01.json … api-06.json
# traducir cada parte a parts/api-01.en.json …
node docs/web/tools/merge-api-i18n.js       # reconstruye i18n/api.en.json
```

`api.en.template.json`, `parts/` y `status.json` son de trabajo y no se
commitean. La instantánea que sí viaja en el repo es `api.en.json`.

## Guías internas

`docs/*.md` se publica en `/docs/`. Su traducción vive en `docs/en/*.md` con el
mismo nombre de fichero. `gen-text.js` copia cada árbol a su idioma y
`check-i18n.js` compara los nombres.

## Ficheros generados

No se commitean: `content/api-data*.js`, `en/llms*.txt`, `en/**/index.html`,
`en/**/*.md`, `en/docs/`, `i18n/status.json`, `api.en.template.json`, `params.todo.json`
y `i18n/parts/`. Sí se commitean `api.json`, `api.en.json`, `api.en.params.json`,
`index.html` y `en/index.html` como instantáneas que valida la CI. La plantilla y el
`params.todo.json` se regeneran con `gen-api.js --template` y `extract-params-i18n.js`.

## Glosario

| Español | Inglés |
|---|---|
| ped | ped |
| blip | blip |
| pickup | pickup |
| streaming | streaming |
| hook / handler | hook / handler |
| loader | loader |
| desplegar | deploy |
| armadura | armour |
| rumbo | heading |
| partida | save game / session |
| hilo del juego | game thread |
| coche / vehículo | car / vehicle |
| jugador | player |
| mundo | world |
| tecla | key |

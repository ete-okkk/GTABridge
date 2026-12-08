# English translation (i18n)

The site publishes two trees with the same content:

- `/` — Spanish (`docs/web/content/*.js`).
- `/en/` — English (`docs/web/content/en/*.js`).

Every page has a twin with the **same `id`**, `group` and `order`. Page ids and anchors
(`id="..."`) are not translated: they are the key for cross links (`#/id@anchor`).

## Adding or translating a page

1. Copy `content/<id>.js` to `content/en/<id>.js`.
2. Translate `title`, `summary`, `tags`, the HTML of `body` and the comments in the code blocks.
   Do not touch identifiers, paths, opcodes, addresses, classes or API names.
3. Add `lang: 'en'` to the `GTABridgeDocs.page` object.
4. Add the `<script>` to the `<!-- lang:en -->` block of [`tools/shell.html`](../tools/shell.html).
5. Run:

   ```powershell
   node docs/web/tools/gen-api.js
   node docs/web/tools/build-static.js
   node docs/web/tools/check-i18n.js --strict
   ```

   The check compares ids, anchors and internal links. Without `--strict` it warns; with
   `--strict` it fails.

## API reference

The reference comes from the English `///` comments in C# (`gen-api.js`) and from
`tools/CommandGen/data/descriptions.json` (the `GTABridge.Gameplay` commands). The English snapshot
is `docs/web/api.en.json`; the generator only adds automatic descriptions for fields, properties and
parameters without docs.

The Spanish edition is frozen in [`api.es.json`](api.es.json) and overlaid by `gen-api.js` when it
writes `api.json`:

```json
{
  "types": {
    "CVehicle": { "summary": "...", "remarks": "...", "enumValues": { "Bike": "..." } }
  },
  "members": {
    "CVehicle|public void SetColors(int, int);": {
      "summary": "...",
      "returns": "...",
      "value": "...",
      "note": "...",
      "params": { "primary": "...", "secondary": "..." }
    }
  }
}
```

- Member keys are `id|signature` and `gen-api.js` builds them; do not write them by hand.
- The overlay is a **compatibility layer for `/` only**. The code is now documented in English, so
  new or edited docs are English-only; you do not need to add Spanish entries.
- If you need to add a Spanish entry, use the same keys the English snapshot shows for that type or
  member and keep identifiers, opcodes and addresses untouched.

Regenerate the snapshots with:

```powershell
node docs\web\tools\gen-api.js
```

## Internal guides

`docs/*.md` is published at `/docs/`. Its translation lives in `docs/en/*.md` with the same file
name. `gen-text.js` copies each tree to its language and `check-i18n.js` compares the names.

## Generated files

Not committed: `content/api-data*.js`, `en/llms*.txt`, `en/**/index.html`, `en/**/*.md`,
`en/docs/`, `i18n/status.json` and the per-page static HTML. Committed: `api.json`, `api.en.json`,
`i18n/api.es.json`, `index.html` and `en/index.html` as the snapshots CI validates.

## Glossary

| Spanish | English |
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

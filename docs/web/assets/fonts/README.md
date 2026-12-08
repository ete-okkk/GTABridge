# Documentation fonts

`woff2` files with the **latin** subset served from this same directory: the site makes no
third-party requests and keeps working offline.

| File | Family | Use | License |
|---|---|---|---|
| `newsreader-var.woff2` | Newsreader (variable, 400–600) | headings | OFL 1.1 — `OFL-Newsreader.txt` |
| `ibm-plex-sans-var.woff2` | IBM Plex Sans (variable, 400–600) | text | OFL 1.1 — `OFL-IBM-Plex.txt` |
| `ibm-plex-mono-400/500/600.woff2` | IBM Plex Mono | code, labels, data | OFL 1.1 — `OFL-IBM-Plex.txt` |

The `@font-face` rules are in `../css/fonts.css`. If the family changes, replace the `.woff2`
files, adjust that CSS, update the table and keep the license text: the OFL requires distributing
it together with the fonts.

Source: [Google Fonts](https://fonts.google.com/) (latin subset, `woff2`). Keywords in
`style.css`: `--serif`, `--sans`, `--mono`.

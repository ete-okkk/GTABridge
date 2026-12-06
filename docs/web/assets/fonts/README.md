# Fuentes de la documentación

Ficheros `woff2` con el subconjunto **latin** servidos desde este mismo directorio: la web no hace
peticiones a terceros y sigue funcionando sin conexión.

| Fichero | Familia | Uso | Licencia |
|---|---|---|---|
| `newsreader-var.woff2` | Newsreader (variable, 400–600) | títulos | OFL 1.1 — `OFL-Newsreader.txt` |
| `ibm-plex-sans-var.woff2` | IBM Plex Sans (variable, 400–600) | texto | OFL 1.1 — `OFL-IBM-Plex.txt` |
| `ibm-plex-mono-400/500/600.woff2` | IBM Plex Mono | código, etiquetas, datos | OFL 1.1 — `OFL-IBM-Plex.txt` |

Los `@font-face` están en `../css/fonts.css`. Si se cambia de familia, sustituye los `.woff2`, ajusta
ese CSS, actualiza la tabla y conserva el texto de licencia: la OFL obliga a distribuirla junto con
las fuentes.

Origen: [Google Fonts](https://fonts.google.com/) (subconjunto latin, `woff2`). Palabras clave en
`style.css`: `--serif`, `--sans`, `--mono`.

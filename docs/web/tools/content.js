/* =====================================================================
   GTABridge — lista de ficheros de contenido por idioma.

   shell.html tiene dos bloques:

     <!-- lang:es --> ... <!-- /lang:es -->
     <!-- lang:en --> ... <!-- /lang:en -->

   Este módulo los lee para que build-static.js, gen-text.js y gen-pack.js
   compartan una única lista. La fuente sigue siendo la plantilla: para
   añadir una página se añade su <script> en el bloque de cada idioma.
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');

const CONTENT_RE = /<script\s+src="(?:\{\{REL\}\})?(content\/[^"]+\.js)"/g;

function block(html, lang) {
  const re = new RegExp('<!-- lang:' + lang + ' -->([\\s\\S]*?)<!-- /lang:' + lang + ' -->');
  const m = re.exec(html);
  return m ? m[1] : null;
}

function contentFiles(html, lang) {
  const scope = block(html, lang);
  if (scope == null) {
    throw new Error('No hay bloque <!-- lang:' + lang + ' --> en shell.html');
  }
  const files = [];
  CONTENT_RE.lastIndex = 0;
  let m;
  while ((m = CONTENT_RE.exec(scope))) {
    if (m[1] === 'content/api-data.js' || m[1] === 'content/api-data.en.js') continue;
    files.push(m[1]);
  }
  return files;
}

/* Deja solo el bloque del idioma pedido y quita los marcadores. El resto de
   la plantilla (cabecera, scripts comunes, app.js) se conserva. */
function stripLangBlocks(html, lang) {
  return String(html).replace(
    /<!-- lang:([a-z]{2}) -->([\s\S]*?)<!-- \/lang:\1 -->/g,
    function (all, code, body) {
      return code === lang ? body : '';
    });
}

/* Quita del HTML los <script> de contenido que aún no existen. Permite
   publicar el árbol inglés mientras la traducción avanza: la página que
   falta no se registra y check-i18n.js la lista como pendiente. */
function pruneMissingScripts(html, webDir) {
  return String(html).replace(
    /^[ \t]*<script\s+src="\{\{REL\}\}(content\/[^"]+\.js)"><\/script>[ \t]*\r?\n?/gm,
    function (all, relative) {
      return fs.existsSync(path.join(webDir, relative)) ? all : '';
    });
}

module.exports = {
  block: block,
  contentFiles: contentFiles,
  stripLangBlocks: stripLangBlocks,
  pruneMissingScripts: pruneMissingScripts
};

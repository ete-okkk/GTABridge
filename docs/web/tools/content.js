/* =====================================================================
   GTABridge — list of content files per language.

   shell.html has two blocks:

     <!-- lang:es --> ... <!-- /lang:es -->
     <!-- lang:en --> ... <!-- /lang:en -->

   This module reads them so that build-static.js, gen-text.js and gen-pack.js
   share a single list. The source is still the template: to add a page you add
   its <script> in the block of each language.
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
    throw new Error('No <!-- lang:' + lang + ' --> block in shell.html');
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

/* Keeps only the block of the requested language and removes the markers. The
   rest of the template (head, common scripts, app.js) is preserved. */
function stripLangBlocks(html, lang) {
  return String(html).replace(
    /<!-- lang:([a-z]{2}) -->([\s\S]*?)<!-- \/lang:\1 -->/g,
    function (all, code, body) {
      return code === lang ? body : '';
    });
}

/* Removes from the HTML the content <script> tags that do not exist yet. It
   allows publishing the English tree while the translation advances: the
   missing page is not registered and check-i18n.js lists it as pending. */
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

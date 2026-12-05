# Git, ramas y worktrees

> **Regla de oro:** antes de leer `TASKS.md`, `PLAN.md` o `docs/`, y antes de tocar código,
> sincroniza el worktree. Un HEAD desfasado produce verificaciones falsas aunque los documentos
> sean correctos.

## Por qué existe esta página

El 2026-12-05 el worktree de trabajo estaba **9 commits por detrás de `origin/master`**. El trabajo
no se había perdido: los modelos tipados (`2.7.1`), la plantilla y el ejemplo `.cs` suelto estaban
commiteados y pusheados en `master`. Pero el checkout que se usó para verificar el backlog seguía en
`db093ef`, así que `TASKS.md` y `PLAN.md` parecían decir que esas tareas seguían pendientes.

No fue un problema de push. Fue un problema de **no sincronizar antes de leer**. Por eso las reglas
cubren las dos direcciones: `fetch`/fast-forward al empezar y push inmediato al commitear.

## Modelo

- `origin/master` es la **única referencia de integración**. El proyecto no usa PRs ni ramas de
  larga vida; los worktrees son checkouts de trabajo, no historias paralelas.
- Cada worktree tiene **una rama** y esa rama debe seguir `origin/master` (o su propia rama remota
  si algún día se abre una PR).
- La fuente de verdad es el **commit remoto**, no la copia local de `TASKS.md`/`PLAN.md`.
- Los worktrees son **efímeros**: se crean desde `origin/master` y se eliminan al terminar.

## Reglas

1. **Sincroniza al empezar.** `git fetch --prune` y compara `HEAD` con `origin/master`:

   ```powershell
   .\sync.ps1 -All
   ```

   - `0 0` → adelante.
   - `0 N` → estás detrás: fast-forward antes de leer o editar.
   - `N 0` → tienes commits sin pushear: pushea ya.
   - `N M` → divergió: rebase sobre `origin/master`, nunca un merge con commit en `master`.

2. **Nunca analices un HEAD desfasado.** Si no puedes sincronizar (sin red, cambios locales),
   dilo explícitamente y cita el commit. No afirmes "esto está pendiente" leyendo documentos viejos.

3. **Cada commit se publica antes de cambiar de worktree, de tarea o de responder "está hecho".**
   El push forma parte del commit; no se deja un commit "para luego".

4. **Un worktree = una rama.** No hagas checkout de la misma rama en dos worktrees. No dejes
   worktrees aparcados después de integrar su trabajo.

5. **Prohibido** `git push --force` sobre `master`, `git reset --hard` sobre ramas compartidas y
   reescribir commits ya publicados.

6. **Antes de `release.ps1`**, `.\sync.ps1 -Check` debe estar en verde además de las comprobaciones
   que ya hace el script (rama `master`, árbol limpio, tests).

## Flujo de una tarea

```powershell
# 1. Empezar: remote al día y worktree en el commit correcto
.\sync.ps1 -All
.\sync.ps1 -All -Pull        # si el paso anterior dijo "behind" y el árbol está limpio

# 2. Trabajar y commitear
git add ...
git commit -m "..."

# 3. Publicar inmediatamente
.\sync.ps1 -Push             # equivale a git push; configura upstream si falta

# 4. Antes de cambiar de contexto, comprobar que no queda nada local
.\sync.ps1 -All
```

Si otro worktree estaba detrás, después de tu push quedará detrás de nuevo. Eso es normal: la regla
es que **cada worktree se sincroniza al empezar**, no que todos estén permanentemente al día.

## Estados y resolución

| Estado (`ahead`, `behind`) | Significado | Acción |
|---|---|---|
| `0 0` | Al día | Nada |
| `0 N` | Detrás, sin commits propios | `.\sync.ps1 -All -Pull` (fast-forward) |
| `N 0` | Commits sin pushear | `.\sync.ps1 -Push` |
| `N M` | Divergió | `git fetch`, `git rebase origin/master`; resolver y volver a pushear |
| — | Árbol sucio | Commitear o apartar antes de un `-Pull`; `sync.ps1` no toca worktrees sucios |
| — | Detached HEAD | Crear rama (`git switch -c ...`) antes de commitear |
| — | Sin upstream | `.\sync.ps1 -SetUpstream` |

Si el push es rechazado por non-fast-forward, no uses `--force`: sincroniza y rebase.

## `sync.ps1`

| Comando | Qué hace |
|---|---|
| `.\sync.ps1` | Diagnóstico del worktree actual (hace `fetch` salvo `-NoFetch`) |
| `.\sync.ps1 -All` | Diagnóstico de todos los worktrees |
| `.\sync.ps1 -All -Pull` | Fast-forward de los worktrees limpios que solo están detrás |
| `.\sync.ps1 -Pull` | Igual, solo el worktree actual |
| `.\sync.ps1 -Push` | Publica el HEAD actual en `origin/master`; configura upstream si falta |
| `.\sync.ps1 -SetUpstream` | Enlaza la rama actual con `origin/master` |
| `.\sync.ps1 -InstallHooks` | Instala los hooks locales de aviso en el directorio común de hooks |

Códigos de salida: `0` todo correcto, `1` hay worktrees detrás o commits sin pushear, `2` error de
git o del entorno. `-NoFetch` sirve para trabajar sin red usando las referencias locales.

## Hooks locales

`.\sync.ps1 -InstallHooks` copia `tools/git-hooks/*` al directorio de hooks común del repo (afecta a
todos los worktrees):

- **`pre-commit`**: hace `git fetch` y **bloquea el commit** si el worktree está detrás de
  `origin/master`. Evita commitear desde una copia vieja. Escape: `GTABRIDGE_SKIP_SYNC_HOOK=1`.
- **`post-commit`**: avisa si el commit no está pusheado. Si defines `GTABRIDGE_AUTOPUSH=1`, hace
  `git push` automáticamente; si falla, avisa y deja el comando para reintentar.

Los hooks son locales (no se commitean en `.git/hooks`), así que hay que instalarlos una vez por
clon. En CI no se instalan y no afectan al build.

## Ciclo de vida de un worktree

```powershell
# Crear desde el remoto, no desde una rama local potencialmente vieja
git fetch origin --prune
git worktree add ..\mi-worktree -b mi-rama origin/master

# Comprobar que no hay dos worktrees con la misma rama
git worktree list

# Al terminar (con el trabajo ya integrado y pusheado)
git worktree remove ..\mi-worktree
git worktree prune
```

No borres a mano la carpeta de un worktree: usa `git worktree remove` para que Git limpie su
metadatos.

## Cómo comprobar que las reglas funcionan

1. En un worktree, `.\sync.ps1 -All` debe salir `0` en todos.
2. Haz un commit en un worktree y **no** lo pushees: `.\sync.ps1 -All` debe salir `1` y marcar
   `ahead > 0`.
3. Pushea y, en otro worktree limpio, `.\sync.ps1 -All` debe marcar `behind > 0`;
   `.\sync.ps1 -All -Pull` lo deja en `0 0`.
4. Con los hooks instalados, intenta commitear desde el worktree que acabas de poner detrás: el
   `pre-commit` debe bloquearlo con el mensaje de sincronización.

## Problemas típicos

- **"fatal: 'rama' is already checked out"**: otro worktree tiene esa rama. No la fuerces; crea una
  rama distinta o elimina el worktree que ya no uses.
- **El fast-forward falla por archivos sin seguimiento**: muévelos o commitéalos; `-Pull` no borra
  nada.
- **El push se rechaza**: alguien (u otro worktree) publicó antes. `git fetch`, rebase y vuelve a
  pushear.
- **`origin/master` no existe en local**: `git fetch origin --prune`; el script lo intenta antes de
  comparar salvo con `-NoFetch`.

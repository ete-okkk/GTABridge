# Git, branches and worktrees

> **Golden rule:** before reading `TASKS.md`, `PLAN.md` or `docs/`, and before touching code,
> sync the worktree. An outdated HEAD produces false verifications even when the documents
> are correct.

## Why this page exists

On 2026-12-05 the working worktree was **9 commits behind `origin/master`**. The work
had not been lost: the typed models (`2.7.1`), the template and the loose `.cs` example were
committed and pushed on `master`. But the checkout used to verify the backlog was still at
`db093ef`, so `TASKS.md` and `PLAN.md` seemed to say those tasks were still pending.

It was not a push problem. It was a problem of **not syncing before reading**. That is why the rules
cover both directions: `fetch`/fast-forward at the start and immediate push when committing.

## Model

- `origin/master` is the **only integration reference**. The project does not use PRs or long-lived
  branches; worktrees are working checkouts, not parallel histories.
- Each worktree has **one branch** and that branch must follow `origin/master` (or its own remote
  branch if a PR is ever opened).
- The source of truth is the **remote commit**, not the local copy of `TASKS.md`/`PLAN.md`.
- Worktrees are **ephemeral**: they are created from `origin/master` and removed when done.

## Rules

1. **Sync at the start.** `git fetch --prune` and compare `HEAD` with `origin/master`:

   ```powershell
   .\sync.ps1 -All
   ```

   - `0 0` → go ahead.
   - `0 N` → you are behind: fast-forward before reading or editing.
   - `N 0` → you have commits without pushing: push now.
   - `N M` → diverged: rebase onto `origin/master`, never a merge with a commit on `master`.

2. **Never analyze an outdated HEAD.** If you cannot sync (no network, local changes),
   say so explicitly and cite the commit. Do not claim "this is pending" by reading old documents.

3. **Every commit is published before changing worktree, task or answering "it is done".**
   The push is part of the commit; no commit is left "for later".

4. **One worktree = one branch.** Do not check out the same branch in two worktrees. Do not leave
   worktrees parked after integrating their work.

5. **Forbidden**: `git push --force` on `master`, `git reset --hard` on shared branches and
   rewriting already published commits.

6. **Before `release.ps1`**, `.\sync.ps1 -Check` must be green in addition to the checks
   the script already does (`master` branch, clean tree, tests).

## A task's flow

```powershell
# 1. Start: remote up to date and worktree on the right commit
.\sync.ps1 -All
.\sync.ps1 -All -Pull        # if the previous step said "behind" and the tree is clean

# 2. Work and commit
git add ...
git commit -m "..."

# 3. Publish immediately
.\sync.ps1 -Push             # equivalent to git push; sets upstream if missing

# 4. Before changing context, check that nothing is left local
.\sync.ps1 -All
```

If another worktree was behind, after your push it will be behind again. That is normal: the rule
is that **each worktree syncs at the start**, not that all of them are permanently up to date.

## States and resolution

| State (`ahead`, `behind`) | Meaning | Action |
|---|---|---|
| `0 0` | Up to date | Nothing |
| `0 N` | Behind, with no own commits | `.\sync.ps1 -All -Pull` (fast-forward) |
| `N 0` | Commits without pushing | `.\sync.ps1 -Push` |
| `N M` | Diverged | `git fetch`, `git rebase origin/master`; resolve and push again |
| — | Dirty tree | Commit or stash before a `-Pull`; `sync.ps1` does not touch dirty worktrees |
| — | Detached HEAD | Create a branch (`git switch -c ...`) before committing |
| — | No upstream | `.\sync.ps1 -SetUpstream` |

If the push is rejected for non-fast-forward, do not use `--force`: sync and rebase.

## `sync.ps1`

| Command | What it does |
|---|---|
| `.\sync.ps1` | Diagnosis of the current worktree (it does `fetch` unless `-NoFetch`) |
| `.\sync.ps1 -All` | Diagnosis of all worktrees |
| `.\sync.ps1 -All -Pull` | Fast-forward of the clean worktrees that are only behind |
| `.\sync.ps1 -Pull` | Same, only the current worktree |
| `.\sync.ps1 -Push` | Publishes the current HEAD to `origin/master`; sets upstream if missing |
| `.\sync.ps1 -SetUpstream` | Links the current branch with `origin/master` |
| `.\sync.ps1 -InstallHooks` | Installs the local warning hooks in the common hooks directory |

Exit codes: `0` all correct, `1` there are worktrees behind or commits without pushing, `2` git or
environment error. `-NoFetch` is for working without a network using the local references.

## Local hooks

`.\sync.ps1 -InstallHooks` copies `tools/git-hooks/*` to the repo's common hooks directory (it affects
all worktrees):

- **`pre-commit`**: does `git fetch` and **blocks the commit** if the worktree is behind
  `origin/master`. It prevents committing from an old copy. Escape: `GTABRIDGE_SKIP_SYNC_HOOK=1`.
- **`post-commit`**: warns if the commit is not pushed. If you define `GTABRIDGE_AUTOPUSH=1`, it does
  `git push` automatically; if it fails, it warns and leaves the command to retry.

The hooks are local (they are not committed in `.git/hooks`), so they must be installed once per
clone. In CI they are not installed and do not affect the build.

## Worktree lifecycle

```powershell
# Create from the remote, not from a potentially old local branch
git fetch origin --prune
git worktree add ..\mi-worktree -b mi-rama origin/master

# Check that there are no two worktrees with the same branch
git worktree list

# When done (with the work already integrated and pushed)
git worktree remove ..\mi-worktree
git worktree prune
```

Do not delete a worktree folder by hand: use `git worktree remove` so that Git cleans up its
metadata.

## How to check that the rules work

1. In a worktree, `.\sync.ps1 -All` must exit `0` on all of them.
2. Make a commit in a worktree and **do not** push it: `.\sync.ps1 -All` must exit `1` and mark
   `ahead > 0`.
3. Push and, in another clean worktree, `.\sync.ps1 -All` must mark `behind > 0`;
   `.\sync.ps1 -All -Pull` leaves it at `0 0`.
4. With the hooks installed, try to commit from the worktree you just put behind: the
   `pre-commit` must block it with the sync message.

## Typical problems

- **"fatal: 'rama' is already checked out"**: another worktree has that branch. Do not force it; create a
  different branch or remove the worktree you no longer use.
- **The fast-forward fails because of untracked files**: move them or commit them; `-Pull` deletes
  nothing.
- **The push is rejected**: someone (or another worktree) published first. `git fetch`, rebase and push
  again.
- **`origin/master` does not exist locally**: `git fetch origin --prune`; the script tries that before
  comparing unless you pass `-NoFetch`.

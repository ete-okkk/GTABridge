# Publication — task list

> Status: **2026-12-07. 1.0.5 published; previous releases and tags withdrawn from GitHub.** The
> `v1.0.5` moves the comments and the XML/IntelliSense of the code to English, regenerates the 637
> wrappers from the English descriptions, keeps the bilingual site (`/` Spanish, `/en/` English)
> with the Spanish API reference in `docs/web/i18n/api.es.json` and fixes the layout flash of the
> static pages. No API changes. It carries Studio 0.4.0, the loader, the zip and the two `.nupkg`.
> The only thing left is to upload the 1.0.5 `.nupkg` to nuget.org; the 1.0.2 ones remain on NuGet
> and **have to be unlisted** (1.0.0 is unlisted). The Discord and the `GTABridge.*` prefix
> reservation are also still pending.

## Decisions made

- **Version 1.0.0.** It is the first publication with the `GTABridge.*` IDs; 1.2.0/1.3.0 were
  internal before the rename. A NuGet version cannot be deleted, only unlisted.
- **Public repository** (decision 2026-12-05). The code is published under the MIT licence, like the
  original project, so that people find it, use it and give it stars. GitHub Pages, Issues and
  Discussions are enabled; the project remains **closed to contributions** (no PRs).
- **The loader travels in the package.** `GTABridge.VC` includes `GTABridgeLoader.asi` and `Deploy`
  copies it next to `gta-vc.exe`. The GitHub Release with the zip is a convenience, not a
  requirement.
- **No `nuget.config` in the template.** Inside the repo it uses `artifacts\` if it exists; outside
  it restores from nuget.org.

## Why public

- GitHub Pages gives a stable URL for the documentation and the API reference
  (`https://ete-okkk.github.io/GTABridge/`), without separate hosting.
- Issues and Discussions give an indexable bug and questions channel, in addition to Discord.
- The repo is the calling card: README, banner, topics, licence and releases.
- GitHub stars and traffic are the reach metric that NuGet does not give.

## Phase A — Open the repository (before publishing anything)

### A.1 Security check (already done, repeat if there are changes)

- [x] No `local.props`, logs, dumps, `artifacts/`, `packages/`, `.nupkg`, `.zip` or `crash-*` in
      **the whole** history (`git log --all --name-only`).
- [x] No tokens, API keys or passwords in the current tree.
- [x] `.gitignore` covers `local.props`, `*.log`, `artifacts/`, `packages/`, dumps and crashes.
- [x] Review `git status` and that the last commit is the one you want to show.
- [x] Decide what to do about `C:\Users\ete` embedded in the PDB of the precompiled loader: it only
      reveals the username, which is already in the `ete-okkk` handle; it is not a secret.

### A.2 Change the visibility

1. GitHub → repo → **Settings → General → Danger Zone → Change visibility → Public**.
2. Confirm the name: `ete-okkk/GTABridge`.
3. In **About** (gear on the landing page):
   - **Description:** `A .NET SDK and runtime bridge for Grand Theft Auto: write plugins and mods in C# with the game's real classes. GTA Vice City 1.0 EN.`
   - **Website:** `https://ete-okkk.github.io/GTABridge/` (it is filled in when Pages is active).
   - **Topics:** `gta`, `gta-vice-city`, `vice-city`, `modding`, `csharp`, `dotnet`,
     `net-framework`, `plugin-sdk`, `sdk`, `game-modding`, `asi`.
   - **Social preview:** upload `assets/banner.png` (Settings → General → Social preview).
4. Check that GitHub detects the MIT licence on the landing page.

### A.3 Issues, Discussions and security

- [x] **Issues:** enabled (Settings → General → Features → Issues).
- [x] **Discussions:** enabled (Settings → General → Features → Discussions). Minimum
      categories: *Q&A*, *Show and tell*, *Ideas*.
- [x] **Bug template:** it is already in `.github/ISSUE_TEMPLATE/bug_report.yml`; check that it
      appears when clicking *New issue*.
- [ ] **Private vulnerability reporting:** enable it if you want a private channel for security
      bugs (Settings → Code security).

## Phase B — GitHub Pages

The workflow already exists (`.github/workflows/pages.yml`) and skips itself while the repo is private.

1. **Settings → Pages → Build and deployment → Source: GitHub Actions.**
   (The workflow also tries to enable it with `enablement: true`.)
2. Run the workflow: **Actions → Pages → Run workflow** (or push anything to `master`).
3. Wait for the `deploy` job and check:
   - `https://ete-okkk.github.io/GTABridge/`
   - the API reference loads (`#/api`) and the search works.

- [x] Pages active and URL accessible without login.
- [x] `docs/web` is regenerated in CI (the API is not committed).

## Phase C — Publish the packages on NuGet

Mandatory order: first the SDK, then the template.

**Web (recommended for the launch):**

1. `https://www.nuget.org/packages/manage/upload`.
2. Upload `artifacts\GTABridge.VC.1.0.0.nupkg`, review the metadata and publish.
3. Upload `artifacts\GTABridge.VC.Templates.1.0.0.nupkg` and publish.

**CLI with API key** (Account → API Keys → *Push new packages and package versions*,
glob `GTABridge.*`):

```powershell
dotnet nuget push artifacts\GTABridge.VC.1.0.0.nupkg `
  --api-key <KEY> --source https://api.nuget.org/v3/index.json
dotnet nuget push artifacts\GTABridge.VC.Templates.1.0.0.nupkg `
  --api-key <KEY> --source https://api.nuget.org/v3/index.json
```

- [x] `GTABridge.VC` 1.0.0 published.
- [x] `GTABridge.VC.Templates` 1.0.0 published.
- [x] The package page shows the README, the icon and the MIT licence.

## Phase D — GitHub Release

> There is already a `1.0` tag from 2020 from the original project. The new one is **`v1.0.0`**.

**Mandatory composition of every SDK release:**

| Asset | Contents |
|---|---|
| `GTABridge.VC-<version>.zip` | `GTABridgeLoader.asi` at the root and the `GTABridge\` folder with the full runtime (`GTABridge.dll`, EasyHook, `System.*`, README and licences). **Zero factory mods.** |
| `GTABridgeLoader.asi` | The loader on its own, for those who already have the folder installed. |
| `GTABridge.Studio-<version>.zip` | GTABridge Studio at the most recent version of the `.csproj`. |
| `GTABridge.Designer-<version>.zip` | GTABridge Designer (x86, net48) at the most recent version of its `.csproj`. |
| `GTABridge.VC.<version>.nupkg` | The SDK's NuGet package. |
| `GTABridge.VC.Templates.<version>.nupkg` | The `dotnet new` template. |

`release.ps1` builds and attaches the six. `GTABridge.Smoke.net.dll` or any test project from the
root is not uploaded.

**Automatic (with `gh` authenticated):**

```powershell
.\release.ps1 -Version 1.0.1 -Update -Publish -Branch "ete-okkk/SDK"
```

`-Update` does not create tags: it rebuilds the artefacts and replaces the assets of the existing
release with `gh release upload --clobber`. For a new version, use `-Version X.Y.Z -Tag -Publish`.

**Manual:** create the release on GitHub with:
- Tag: `v<version>` (target `master`).
- Title: `GTABridge <version>`.
- Attachments: the five assets from the table above.
- Notes: what the zip includes, loader included, Studio, link to NuGet and Pages.

- [x] Releases `v1.0.0` and `v1.0.1` published and **withdrawn** on 2026-12-06; only `v1.0.5` remains.
- [x] Release `v1.0.2` published with the minimal template and Studio 0.3.1.
- [x] `GTABridge.VC.1.0.2.nupkg` and `GTABridge.VC.Templates.1.0.2.nupkg` uploaded to nuget.org.
- [x] **1.0.3** verified in a session (`gtabridge-2026-12-06_202926.log`); its release and tag were
      **withdrawn** on 2026-12-06. The 1.0.3 packages remain on nuget.org.
- [x] **1.0.4** verified in a session (`gtabridge-2026-12-06_225648.log`) and release `v1.0.4`
      **published** with Studio 0.4.0, the loader, the zip and the two `.nupkg` (187/187 tests).
- [x] **1.0.5** published with the bilingual site and the layout fix (187/187 + 146/146 tests);
      release `v1.0.5` **published** with Studio 0.4.0, the loader, the zip and the two `.nupkg`.
- [x] Releases/tags `1.0`, `v1.0.0`, `v1.0.1`, `v1.0.3` and `v1.0.4` withdrawn; only `v1.0.5` remains.
- [ ] Upload `GTABridge.VC.1.0.5.nupkg` and `GTABridge.VC.Templates.1.0.5.nupkg` to nuget.org.
- [x] Release `v1.0.2` **withdrawn** (release and tag deleted): its restart bug made it useless
      compared with 1.0.3. The 1.0.2 packages on nuget.org have to be **unlisted**.
- [x] `GTABridge.VC.1.0.3.nupkg` and `GTABridge.VC.Templates.1.0.3.nupkg` uploaded to nuget.org.
- [ ] Unlist `GTABridge.VC` 1.0.2 and `GTABridge.VC.Templates` 1.0.2
      (`command from Phase C`, changing the version).
- [x] The zip downloads and contains `GTABridgeLoader.asi` and the `GTABridge\` folder, without `.net.dll`.

## Phase E — Verify from a clean machine

Without `--Artifacts`, without `nuget.config` and with `NUGET_PACKAGES` empty:

```powershell
$env:NUGET_PACKAGES = "$env:TEMP\gtabridge-clean\packages"
dotnet new uninstall GTABridge.VC.Templates
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod --Author "Your name"
cd MiMod
dotnet restore
dotnet build
```

- [x] Restores `GTABridge.VC 1.0.0` from nuget.org (without `NU1101`/`NU1301`).
- [x] `dotnet build` compiles without errors.
- [x] `dotnet build -t:Deploy` with a test `gta-vc.exe` leaves `GTABridgeLoader.asi` next to it
      and the runtime in `GTABridge\`.
- [ ] In a session: log `[GTABridge] ... version 1.0.0`, `loaded MiMod`, **G** creates the vehicle.
- [ ] `GTABRIDGE_SMOKE=1`: `SMOKE OK` in `GTABridge\logs\gtabridge-<date>.log`.

## Phase F — After the first publication

- [ ] Request the **`GTABridge.*` prefix reservation** on nuget.org (Account → Package ID prefix
      reservation) to protect `GTABridge.III`, `GTABridge.SA`, etc.
- [ ] Create the **own Discord** and link it in the repo README, the package README and the web.
      The old GTASDK.NET Discord is not official support.
- [ ] **Junior test** from the public package: a new person writes the 30-line script in
      **< 15 minutes** using only the published documentation. It is the closing criterion
      of Phase 4.
- [ ] Note the evidence (date, version, result) in `TASKS.md` §6.2 and update `PLAN.md`.
- [ ] Review the traffic and stars; the public repo can now be shared on forums/Discord.

## Incident 1.0.0 → 1.0.1

The junior test on a clean installation found this:

- The game started with `GTABridge 1.0.0` and `loaded MiMod`, but with `hooks: 0` and
  `FileNotFoundException` from `EasyHook` (and then from `System.*`).
- The cause: the loader loads `GTABridge.dll` with `Assembly.LoadFrom` from `<game>\GTABridge\`, and
  the CLR did not add that folder to the *probing path*. In a fresh installation, without a previous
  copy of `EasyHook.dll` next to `gta-vc.exe`, the dependencies were not found.
- It was confirmed by copying `EasyHook.dll` to the game root: `hooks: 11` and the Infernus was created.
- **Fix:** `Main.Init` registers an `AssemblyResolve` that resolves the dependencies from the
  `GTABridge.dll` folder, before `Diagnostics` and `GameEvents`. Verified without EasyHook at the
  root: `hooks: 11`, `loaded MiMod` and vehicle created.
- **Publication:** 1.0.1. 1.0.0 is unlisted; it cannot be deleted.

Lesson: the test has to be done **without** a previous installation of the SDK in the game. An old
copy of EasyHook at the root hid the bug.

## How to unlist a version (procedure)

The pencil of **Manage Packages** (`https://www.nuget.org/account/Packages`) opens the *Edit* page of
a specific version, not a menu with "Unlist". Unlisting is a **checkbox that has to be unticked** and
saved:

1. Open the exact version:
   `https://www.nuget.org/packages/<ID>/<version>/Edit`.
2. Untick **«List \<ID\> in search results»** and click **Save**.
3. Check that the public page of that version shows the notice *This package is unlisted* and that
   the API reflects it: `https://api.nuget.org/v3/registration5-gz-semver2/<id>/<version>.json` →
   `"listed": false`.

Notes:

- The Manage Packages table shows as *Latest Version* the last **indexed** version, not the one
  just uploaded: a freshly uploaded version may take a few minutes to be indexed and to show up
  there (the package page itself says: *This package has not been indexed yet*).
- Unlisting does not break those who already depend on that version: it can still be restored by
  exact number. What is avoided is it being the one `1.*` chooses.
- **Do not unlist the last published version** until the new one is indexed, or `dotnet new
  install <template>` is left with nothing to offer.

## After publishing a patch

`dotnet restore` may keep resolving the **previous** version even though the new one is already
indexed: the feed's version list is stored in NuGet's HTTP cache. It happened when publishing 1.0.1
(a clean restore chose 1.0.0 until the cache was cleared). It is not a package bug:

```powershell
dotnet nuget locals http-cache --clear
dotnet restore --force-evaluate
```

On a new machine there is no cache and `1.*` resolves the latest version immediately. To check what
version is published without relying on the cache:

```powershell
(Invoke-RestMethod https://api.nuget.org/v3-flatcontainer/gtabridge.vc/index.json).versions
```

## If something goes wrong

- NuGet **does not allow deleting** a version: it is **unlisted** (see the procedure above) and a
  patch is published.
- If the bug is in the package and the template has not been published yet, it is enough not to
  upload it and fix the SDK.
- If the bug is only in the loader, a patch is published without touching the API; existing mods
  keep compiling because the `PackageReference` is floating (`1.*`).
- If Pages fails, the CI `api-site` artifact still has the downloadable web.

## Closing criterion of 1.0.0

1. The repo is public, with description, topics, licence and social preview.
2. Pages responds at `https://ete-okkk.github.io/GTABridge/`.
3. The two packages are on nuget.org and the template installs from a clean machine.
4. The `v1.0.0` release exists and the zip carries the loader.
5. A mod created only with the published documentation compiles, deploys and is seen in a session.
6. There is an announced support channel (Issues/Discussions + Discord) and the junior test is
   noted down.

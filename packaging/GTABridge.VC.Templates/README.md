# GTABridge.VC.Templates

`dotnet new` template for creating a **GTA Vice City 1.0 EN** plugin with GTABridge.

## From nuget.org (recommended)

```powershell
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MyMod
cd MyMod
Copy-Item local.props.example local.props   # edit the game plugins folder
dotnet build -t:Deploy
```

The project restores `GTABridge.VC` from nuget.org. You do not need to clone the repo: the loader
ships inside the package and `Deploy` copies it next to `gta-vc.exe`.

## From the local packages

Useful if you work in the SDK repo or want to test an unpublished package.

```powershell
.\pack.ps1
$tpl = Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1
dotnet new install $tpl.FullName

dotnet new gtabridge-plugin -n MyMod        # in the repo root: ..\artifacts is added if it exists
cd MyMod
Copy-Item local.props.example local.props   # and edit the game plugins folder
dotnet build -t:Deploy
```

If you create the project **outside** the repo, point it to the `.nupkg` files:

```powershell
dotnet new gtabridge-plugin -n MyMod --Artifacts C:\path\to\SDK\artifacts
```

The template generates the `.csproj` (with a `PackageReference` to `GTABridge.VC`), `Plugin.cs`,
`dev.ps1`, `.gitignore`, `local.props.example` and a README with the steps. Parameters:
`-n` (name), `--Author` (mod author), `--Game vc` and `--Artifacts` (folder with the local
packages; `..\artifacts` by default).

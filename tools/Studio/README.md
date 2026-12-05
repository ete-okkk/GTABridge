# GTABridge Studio

Aplicacion de escritorio para **crear, listar, compilar, desplegar y lanzar** plugins de
[GTABridge](../README.md) sin escribir comandos. Es un atajo opcional: la CLI y `dev.ps1` siguen
siendo el camino documentado.

## Requisitos

- Windows 10/11 x64.
- **.NET SDK 8 o superior** (el mismo que hace falta para compilar un plugin). Studio lo lanza;
  si falta, no puede continuar.
- GTA Vice City **1.0 EN** ya instalado (`gta-vc.exe` de 3 088 896 bytes). Studio no instala ni
  distribuye el juego; la version de Steam y los ejecutables parcheados no valen.
- Salida a **nuget.org** en la primera creacion (plantilla, `GTABridge.VC` y dependencias) o una
  cache/feed local para trabajar sin red.
- Permiso de escritura en la carpeta del juego. Si esta en `Program Files`, Studio ofrece
  reiniciarse elevado (UAC); tambien puedes instalar el juego en otra carpeta.
- Un **editor de codigo** (VS Code, Visual Studio 2022/2026, Zed u otro `.exe`) configurado en
  Ajustes. Studio no trae editor propio.
- C# basico: el asistente deja un `Plugin.cs` que compila y se ejecuta.

## Alcance

Cubre el ciclo crear -> escribir codigo -> compilar -> desplegar -> jugar sin clonar el repo ni
usar la terminal. **P1** anadira el visor de logs, activar/desactivar plugins desplegados, el boton
*Dev loop* y cambiar la version de un proyecto existente; hasta entonces esos pasos se hacen desde
el Explorador, `dev.ps1` o el `.csproj`.

## Instalar y abrir

1. Descomprime `GTABridge.Studio-<version>.zip` en una carpeta, por ejemplo
   `%LOCALAPPDATA%\GTABridge\StudioApp`. El zip se genera con `.\pack-studio.ps1` (o se descarga
   como asset de una release `studio-v*`).
2. Ejecuta `GTABridge.Studio.exe`.
3. La primera vez Windows puede mostrar **SmartScreen** («Windows protegio tu PC») porque el
   ejecutable no esta firmado: *Mas informacion* -> *Ejecutar de todas formas*.

## Flujo rapido

1. **Nuevo**: nombre, autor, carpeta padre, carpeta del juego y version del paquete.
2. Studio instala la plantilla de la misma version, genera el proyecto, fija la version en el
   `.csproj`, escribe `local.props`, compila con `Deploy` y verifica la version resuelta.
3. Al terminar puedes **abrir el editor** o **jugar**.
4. En la lista: **Compilar**, **Desplegar**, **Compilar y desplegar** y **Jugar**. Si el juego esta
   abierto, Studio pregunta antes de cerrarlo para copiar el DLL.

La lista de proyectos vive en `%LOCALAPPDATA%\GTABridge\Studio\projects.json`. La carpeta del juego
se lee del `local.props` de cada proyecto.

## Editor

*Abrir en el editor* usa el editor configurado en **Ajustes**: automatico, VS Code, Visual Studio
2022/2026, Zed, el Explorador u otro ejecutable. Puedes fijar la ruta del `.exe` (`Code.exe`,
`devenv.exe`, `zed.exe`...) para abrir siempre con ese; **Detectar** rellena la ruta instalada y
`...` permite elegirla a mano.

## Juego en Program Files

Si la carpeta `<juego>\GTABridge` no es escribible sin administrador, Studio ofrece reiniciarse
elevado conservando el asistente (`--resume`). Tambien puedes elegir otra carpeta del juego.

## Logs

Al lanzar desde Studio se define `GTABRIDGE_CONSOLE=0` (se puede cambiar en Ajustes). El log del
SDK sigue en `<juego>\GTABridge\logs\`.

## Equivalente por CLI

Todo lo que hace Studio se puede hacer a mano:

```powershell
dotnet new install GTABridge.VC.Templates::1.0.1
dotnet new gtabridge-plugin -n MiPlugin --Author "Tu nombre" -o "C:\Mis Mods\MiPlugin"
# editar MiPlugin.csproj: GTABridge.VC -> 1.0.1
# escribir local.props con <GTABRIDGE_GAME_FOLDER>
dotnet build "C:\Mis Mods\MiPlugin\MiPlugin.csproj" -t:Deploy -v:minimal
```

## Verificacion automatizada

Para CI o pruebas sin clics:

```powershell
GTABridge.Studio.exe --create-headless --name MiPlugin --author Tester `
  --parent "C:\Temp\proyectos" --game "C:\Program Files (x86)\Grand Theft Auto Vice City" `
  --version 1.0.1 --log "C:\Temp\studio.log"
```

El codigo de salida es 0 si todo fue bien. El log incluye lineas `RESULT` con las rutas y la version
resuelta. No es el modo normal de uso.

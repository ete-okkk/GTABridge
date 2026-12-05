using System.Collections;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

// Copia este unico fichero a la carpeta de plugins del juego
// (...\Grand Theft Auto Vice City\GTABridge) y arranca gta-vc.exe.
//
// No hay proyecto ni build: el loader compila el .cs en memoria con Roslyn.
// Para desactivarlo, borra el fichero y reinicia el juego.
//
// Carga una partida y, al entrar en juego, crea un ped con M4, un blip y un
// texto; a los 15 s MissionScope lo limpia solo (ped y blip).

[PluginInfo(
    Id = "EjemploSuelto",
    Name = "Ejemplo suelto",
    Author = "Tu nombre",
    Version = "1.0.0",
    Game = "VC",
    Description = "Un unico .cs: ped con M4, blip y texto que se limpian solos.")]
public sealed class EjemploSuelto : Script
{
    protected override IEnumerator Main()
    {
        yield return Wait.Until(() => Game.IsPlaying);

        // El streaming es explicito, como en Sanny: pedir, esperar, crear.
        yield return Streaming.LoadModel(Model.Male01);
        yield return Streaming.LoadModel(WeaponModel.M4);
        if (!Game.IsPlaying)
            yield break;

        Ped ped;
        Blip blip;

        // Todo lo creado aqui dentro lo borra el scope al salir del using.
        using (MissionScope scope = MissionScope.Begin("Ejemplo suelto"))
        {
            CVector position = Player.Local.Position + new CVector(2f, 2f, 0.5f);

            ped = Ped.Create(Model.Male01, position);
            ped.GiveWeapon(eWeaponType.WEAPONTYPE_M4, 500);

            blip = Blip.AddForCoord(ped.Position, BlipColor.Red);
            Text.Print("GTABridge: ejemplo suelto activo (15 s)", 5000);

            Diagnostics.Info("ped " + ped + " con " + ped.CurrentWeapon +
                "; blip " + blip + "; " + scope);

            yield return Wait.Ms(15000);
            Diagnostics.Info("espera terminada; " + scope + "; ped " + ped + "; blip " + blip);
        }

        // Al cerrar el scope se borran el ped y el blip: no hay Delete() ni Remove().
        Diagnostics.Info("limpieza automatica hecha; ped " + ped + "; blip " + blip);
    }
}

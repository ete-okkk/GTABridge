using System.Collections;
using GTASDK;
using GTASDK.Gameplay;
using GTASDK.ViceCity;

// Copia este unico fichero a la carpeta de plugins del juego
// (...\Grand Theft Auto Vice City\GTASDK.NET) y arranca gta-vc.exe.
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

        using (MissionScope scope = MissionScope.Begin("Ejemplo suelto"))
        {
            CVector position = Player.Local.Position + new CVector(2f, 2f, 0.5f);

            Ped ped = Ped.Create(Model.Male01, position);
            ped.GiveWeapon(eWeaponType.WEAPONTYPE_M4, 500);

            Blip blip = Blip.AddForCoord(ped.Position, BlipColor.Red);
            Text.Print("GTASDK: ejemplo suelto activo (15 s)", 5000);

            Diagnostics.Info("ped " + ped + " con " + ped.CurrentWeapon + "; blip " + blip);
            yield return Wait.Ms(15000);
        }
    }
}

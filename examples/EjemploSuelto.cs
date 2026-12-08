using System.Collections;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

// Copy this single file to the game's plugins folder
// (...\Grand Theft Auto Vice City\GTABridge) and launch gta-vc.exe.
//
// There is no project or build: the loader compiles the .cs in memory with Roslyn.
// To disable it, delete the file and restart the game.
//
// Load a save game and, once in game, it creates a ped with an M4, a blip and a
// text; after 15 s MissionScope cleans it up on its own (ped and blip).

[PluginInfo(
    Id = "EjemploSuelto",
    Name = "Loose sample",
    Author = "Your name",
    Version = "1.0.0",
    Game = "VC",
    Description = "A single .cs: a ped with an M4, a blip and text that clean themselves up.")]
public sealed class EjemploSuelto : Script
{
    protected override IEnumerator Main()
    {
        yield return Wait.Until(() => Game.IsPlaying);

        // Streaming is explicit, as in Sanny: request, wait, create.
        yield return Streaming.LoadModel(Model.Male01);
        yield return Streaming.LoadModel(WeaponModel.M4);
        if (!Game.IsPlaying)
            yield break;

        Ped ped;
        Blip blip;

        // Everything created in here is deleted by the scope when leaving the using.
        using (MissionScope scope = MissionScope.Begin("Loose sample"))
        {
            CVector position = Player.Local.Position + new CVector(2f, 2f, 0.5f);

            ped = Ped.Create(Model.Male01, position);
            ped.GiveWeapon(eWeaponType.WEAPONTYPE_M4, 500);

            blip = Blip.AddForCoord(ped.Position, BlipColor.Red);
            Text.Print("GTABridge: standalone example active (15 s)", 5000);

            Diagnostics.Info("ped " + ped + " with " + ped.CurrentWeapon +
                "; blip " + blip + "; " + scope);

            yield return Wait.Ms(15000);
            Diagnostics.Info("wait finished; " + scope + "; ped " + ped + "; blip " + blip);
        }

        // Closing the scope deletes the ped and the blip: there is no Delete() or Remove().
        Diagnostics.Info("automatic cleanup done; ped " + ped + "; blip " + blip);
    }
}

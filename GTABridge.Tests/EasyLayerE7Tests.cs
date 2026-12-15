using System;
using System.Linq;
using System.Reflection;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Pure guards and reflection surface for P2 E7: easy-layer forces/impulses and generic
    /// entity attachment, CPathFind route queries, Zone audio-zone queries and cDMAudio controls.
    /// Native paths are exercised in game; outside gta-vc.exe every new path must be inert or
    /// throw a clear GameplayException instead of touching game memory.
    /// </summary>
    public class EasyLayerE7Tests
    {
        private static void AssertMethod(Type type, string name, BindingFlags flags)
        {
            Assert.True(type.GetMethods(flags).Any(m => m.Name == name),
                type.Name + "." + name + " is missing");
        }

        [Fact]
        public void E7SurfaceIsPublic()
        {
            foreach (Type type in new[] { typeof(Ped), typeof(Car), typeof(MapObject) })
            {
                const BindingFlags Flags = BindingFlags.Public | BindingFlags.Instance;
                AssertMethod(type, "ApplyForce", Flags);
                AssertMethod(type, "ApplyImpulse", Flags);
                AssertMethod(type, "ApplyTurnForce", Flags);
                AssertMethod(type, "ApplyTurnImpulse", Flags);
                Assert.NotNull(type.GetProperty("TurnSpeed", Flags));
            }
            Assert.NotNull(typeof(MapObject).GetProperty("Velocity", BindingFlags.Public | BindingFlags.Instance));

            AssertMethod(typeof(Ped), "AttachTo", BindingFlags.Public | BindingFlags.Instance);
            AssertMethod(typeof(Ped), "Detach", BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(typeof(Ped).GetProperty("IsAttached", BindingFlags.Public | BindingFlags.Instance));

            AssertMethod(typeof(CPathFind), "DoPathSearch", BindingFlags.Public | BindingFlags.Instance);
            Assert.Equal((byte)0, CPathFind.PathTypeCar);
            Assert.Equal((byte)1, CPathFind.PathTypePed);
            Assert.Equal(100000f, CPathFind.DefaultDistanceLimit);

            AssertMethod(typeof(World), "FindPath", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Zone), "AudioZoneAt", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Zone), "AudioZoneNameAt", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Zone), "AudioZoneIndexAt", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Zone), "AudioZoneByIndex", BindingFlags.Public | BindingFlags.Static);
            Assert.NotNull(typeof(Zone).GetProperty("AudioZoneCount", BindingFlags.Public | BindingFlags.Static));
            Assert.NotNull(typeof(ZoneAudioInfo).GetProperty("IsValid"));

            AssertMethod(typeof(Audio), "SetEffectsMasterVolume", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Audio), "SetMusicMasterVolume", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Audio), "SetEffectsFadeVolume", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Audio), "SetMusicFadeVolume", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Audio), "SetRadioInCar", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Audio), "PlayFrontEndTrack", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Audio), "StopFrontEndTrack", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(Audio), "IsMp3RadioAvailable", BindingFlags.Public | BindingFlags.Static);

            AssertMethod(typeof(CPhysical), "PlacePhysicalRelativeToOtherPhysical", BindingFlags.Public | BindingFlags.Static);
            AssertMethod(typeof(CPhysical), "RemoveRefsToEntity", BindingFlags.Public | BindingFlags.Instance);
            AssertMethod(typeof(CPed), "PositionAttachedPed", BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(typeof(CPed).GetProperty("AttachedTo", BindingFlags.Public | BindingFlags.Instance));
            AssertMethod(typeof(cDMAudio), "SetEffectsMasterVolume", BindingFlags.Public | BindingFlags.Instance);
            AssertMethod(typeof(cDMAudio), "PlayFrontEndTrack", BindingFlags.Public | BindingFlags.Instance);
            AssertMethod(typeof(cDMAudio), "IsMP3RadioChannelAvailable", BindingFlags.Public | BindingFlags.Instance);
        }

        [Fact]
        public void ForcesAcceptFiniteVectorsOnAStaleGuardBeforeTheGame()
        {
            GameplayException e = Assert.Throws<GameplayException>(() => default(Ped).ApplyForce(new CVector(1, 0, 0)));
            Assert.Contains("no longer exists", e.Message);
            Assert.Throws<GameplayException>(() => default(Ped).ApplyImpulse(1, 0, 0));
            Assert.Throws<GameplayException>(() => default(Ped).ApplyTurnForce(1, 0, 0, 1, 2, 3));
            Assert.Throws<GameplayException>(() => default(Ped).ApplyTurnImpulse(default(CVector)));
            Assert.Throws<GameplayException>(() => { CVector v = default(Ped).TurnSpeed; });
            Assert.Throws<GameplayException>(() => default(Ped).Detach());
            Assert.Throws<GameplayException>(() => { bool attached = default(Ped).IsAttached; });
            Assert.Throws<GameplayException>(() => default(Ped).AttachTo(default(Entity), 0, 0, 0));

            Assert.Throws<GameplayException>(() => default(Car).ApplyForce(0, 0, 1));
            Assert.Throws<GameplayException>(() => default(Car).ApplyImpulse(new CVector(0, 1, 0)));
            Assert.Throws<GameplayException>(() => { CVector v = default(Car).TurnSpeed; });

            Assert.Throws<GameplayException>(() => default(MapObject).ApplyForce(new CVector(1, 1, 0)));
            Assert.Throws<GameplayException>(() => default(MapObject).ApplyImpulse(0, 0, 1));
            Assert.Throws<GameplayException>(() => { CVector v = default(MapObject).Velocity; });
            Assert.Throws<GameplayException>(() => { CVector v = default(MapObject).TurnSpeed; });
        }

        [Fact]
        public void FindPathValidatesInputsAndStaysInertWithoutTheGame()
        {
            Assert.Throws<GameplayException>(() =>
                World.FindPath(new CVector(float.NaN, 0, 0), new CVector(1, 0, 0)));
            Assert.Throws<GameplayException>(() =>
                World.FindPath(default(CVector), new CVector(1, float.PositiveInfinity, 0)));
            Assert.Throws<GameplayException>(() =>
                World.FindPath(default(CVector), new CVector(1, 0, 0), true, 0));
            Assert.Throws<GameplayException>(() =>
                World.FindPath(default(CVector), new CVector(1, 0, 0), true, 65));
            Assert.Throws<GameplayException>(() =>
                World.FindPath(default(CVector), new CVector(1, 0, 0), true, 8, -2));
            Assert.Throws<GameplayException>(() =>
                World.FindPath(default(CVector), new CVector(1, 0, 0), true, 8, CPathFind.NodeCount));
            Assert.Throws<GameplayException>(() =>
                World.FindPath(default(CVector), new CVector(1, 0, 0), true, 8, -1, 0f));
            Assert.Throws<GameplayException>(() =>
                World.FindPath(default(CVector), new CVector(1, 0, 0), true, 8, -1, float.NaN));

            CPathNode[] nodes = World.FindPath(default(CVector), new CVector(5, 0, 0));
            Assert.NotNull(nodes);
            Assert.Empty(nodes);
            nodes = World.FindPath(default(CVector), new CVector(5, 0, 0), false, 8);
            Assert.Empty(nodes);

            GameplayException stale = Assert.Throws<GameplayException>(() =>
                World.FindPath(default(CVector), new CVector(5, 0, 0), default(Car)));
            Assert.Contains("no longer exists", stale.Message);
        }

        [Fact]
        public void PathFindWrapperGuardsAndConstants()
        {
            Assert.NotNull(typeof(CPathFind).GetMethod("DoPathSearch",
                BindingFlags.Public | BindingFlags.Instance, null,
                new[] { typeof(byte), typeof(CVector), typeof(int), typeof(CVector), typeof(IntPtr),
                    typeof(short).MakeByRefType(), typeof(short), typeof(CVehicle), typeof(float).MakeByRefType(),
                    typeof(float), typeof(int) }, null));
            Assert.NotNull(typeof(CPathFind).GetMethod("DoPathSearch",
                BindingFlags.Public | BindingFlags.Instance, null,
                new[] { typeof(byte), typeof(CVector), typeof(CVector), typeof(short),
                    typeof(CVehicle), typeof(float), typeof(int) }, null));

            var path = new CPathFind(0);
            short count;
            float distance;
            Assert.False(path.DoPathSearch(CPathFind.PathTypePed, default(CVector), -1, new CVector(1, 0, 0),
                IntPtr.Zero, out count, 8, null, out distance, 100000f, -1));
            Assert.Equal((short)0, count);
            Assert.Equal(0f, distance);

            CPathNode[] empty = path.DoPathSearch(CPathFind.PathTypePed, default(CVector),
                new CVector(1, 0, 0), 8);
            Assert.NotNull(empty);
            Assert.Empty(empty);
            Assert.Empty(path.DoPathSearch(CPathFind.PathTypePed, default(CVector),
                new CVector(1, 0, 0), 0));
            Assert.Empty(path.DoPathSearch(CPathFind.PathTypePed,
                new CVector(float.NaN, 0, 0), new CVector(1, 0, 0), 8));
            Assert.Empty(CPathFind.ThePaths.DoPathSearch(CPathFind.PathTypeCar,
                default(CVector), new CVector(1, 0, 0), 8));

            // A byte route type has no route when the pathfinder/GTA image is not present.
            Assert.Empty(CPathFind.ThePaths.DoPathSearch(CPathFind.PathTypePed,
                default(CVector), default(CVector), 8, null, 100000f, -1));
        }

        [Fact]
        public void ZoneAudioQueriesValidateAndReturnDefaultsOutsideTheGame()
        {
            ZoneAudioInfo invalid = default(ZoneAudioInfo);
            Assert.False(invalid.IsValid);
            Assert.Equal("ZoneAudioInfo(invalid)", invalid.ToString());

            Assert.Throws<GameplayException>(() => Zone.AudioZoneIndexAt(new CVector(float.NaN, 0, 0)));
            Assert.Throws<GameplayException>(() => Zone.AudioZoneAt(new CVector(0, 0, float.PositiveInfinity)));
            Assert.Throws<GameplayException>(() => Zone.AudioZoneNameAt(new CVector(0, float.NaN, 0)));

            Assert.Equal(-1, Zone.AudioZoneIndexAt(default(CVector)));
            Assert.Equal(0, Zone.AudioZoneCount);
            ZoneAudioInfo audio = Zone.AudioZoneAt(default(CVector));
            Assert.False(audio.IsValid);
            Assert.Equal(string.Empty, Zone.AudioZoneNameAt(default(CVector)));
            Assert.Null(Zone.AudioZoneByIndex(-1));
            Assert.Null(Zone.AudioZoneByIndex(0));
            Assert.Null(Zone.AudioZoneByIndex(999));

            CVector point = default(CVector);
            Assert.Equal(-1, CTheZones.FindAudioZoneIndex(ref point));
            Assert.Null(CTheZones.GetAudioZoneByIndex(-1));
            Assert.Null(CTheZones.GetAudioZoneByIndex(0));
            Assert.Null(CTheZones.FindAudioZone(ref point));
        }

        [Fact]
        public void AudioManagerControlsGuardTheGameAndRawWrapperIsInert()
        {
            GameplayException e = Assert.Throws<GameplayException>(() => Audio.SetEffectsMasterVolume(100));
            Assert.Contains("no game is attached", e.Message);
            Assert.Throws<GameplayException>(() => Audio.SetMusicMasterVolume(100));
            Assert.Throws<GameplayException>(() => Audio.SetEffectsFadeVolume(100));
            Assert.Throws<GameplayException>(() => Audio.SetMusicFadeVolume(100));
            Assert.Throws<GameplayException>(() => Audio.SetRadioInCar(2));
            Assert.Throws<GameplayException>(() => Audio.PlayFrontEndTrack(0, 0));
            Assert.Throws<GameplayException>(() => Audio.StopFrontEndTrack());
            Assert.Throws<GameplayException>(() => Audio.IsMp3RadioAvailable());

            var raw = new cDMAudio(IntPtr.Zero);
            raw.PlayFrontEndSound(1, 0);
            raw.PlayLoadedMissionAudio(0);
            raw.ClearMissionAudio(1);
            raw.PlayLoadedMissionAudio(2);
            raw.ClearMissionAudio(255);
            raw.PreloadMissionAudio(0, "TEST");
            raw.PreloadMissionAudio(0, null);
            raw.PreloadMissionAudio(0, "");
            raw.PreloadMissionAudio(0, "1234567890123456");
            raw.PlayOneShot(0, 0, float.NaN);
            raw.SetRadioInCar(1);
            raw.PlayFrontEndTrack(0, 0);
            raw.StopFrontEndTrack();
            Assert.False(raw.IsMP3RadioChannelAvailable());
            raw.SetEffectsFadeVol(200);
            raw.SetMusicFadeVol(10);
            raw.SetEffectsMasterVolume(127);
            raw.SetMusicMasterVolume(0);

            // The global wrapper also guards itself outside the executable.
            Assert.False(cDMAudio.DMAudio.IsMP3RadioChannelAvailable());
            cDMAudio.DMAudio.SetEffectsMasterVolume(255);
            cDMAudio.DMAudio.PlayFrontEndTrack(0, 1);
            cDMAudio.DMAudio.StopFrontEndTrack();
        }

        [Fact]
        public void PhysicalAttachmentMethodsAreDeclared()
        {
            // Raw CEntity/CPed/CPhysical wrappers bind native delegates in generated partials,
            // so outside the game only their metadata is safe to inspect here.
            Assert.NotNull(typeof(CPhysical).GetMethod("PlacePhysicalRelativeToOtherPhysical",
                BindingFlags.Public | BindingFlags.Static));
            Assert.NotNull(typeof(CPhysical).GetMethod("RemoveRefsToEntity",
                BindingFlags.Public | BindingFlags.Instance));
            Assert.NotNull(typeof(CPed).GetMethod("PositionAttachedPed",
                BindingFlags.Public | BindingFlags.Instance));
            Assert.NotNull(typeof(CPed).GetProperty("AttachedTo",
                BindingFlags.Public | BindingFlags.Instance));
            Assert.NotNull(typeof(CEntity).GetMethod("AttachToRwObject",
                BindingFlags.Public | BindingFlags.Instance));
            Assert.NotNull(typeof(CEntity).GetMethod("DetachFromRwObject",
                BindingFlags.Public | BindingFlags.Instance));
        }
    }
}

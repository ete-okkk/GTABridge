using System;
using System.IO;
using GTABridge;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Build detection. The cases that do not need the game run always; the fingerprint
    /// and image-byte checks only run when a real gta-vc.exe is available
    /// (GTABRIDGE_VC_EXE, or the standard install path).
    /// </summary>
    public class GameInfoTests
    {
        [Fact]
        public void UnknownExecutableIsNotMistakenForAGame()
        {
            GameInfo.DetectFrom(Path.Combine(Environment.SystemDirectory, "notepad.exe"));

            Assert.Null(GameInfo.Game);
            Assert.Equal(GTAVersion.UNKNOWN, GameInfo.Version);
            Assert.False(GameInfo.IsRecognised);
        }

        [Fact]
        public void MissingPathAndNullDoNotThrow()
        {
            GameInfo.DetectFrom(@"C:\does\not\exist\gta-vc.exe");
            Assert.Equal(GTAVersion.UNKNOWN, GameInfo.Version);

            GameInfo.DetectFrom(null);
            Assert.Equal(GTAVersion.UNKNOWN, GameInfo.Version);
        }

        [Fact]
        public void TryReadImageBytesRejectsBadInput()
        {
            string exe = TestSupport.FindGameExecutable();
            byte[] data;

            Assert.False(GameInfo.TryReadImageBytes(null, 0x4A4410, 5, out data));
            Assert.False(GameInfo.TryReadImageBytes(exe, 0x4A4410, 0, out data));

            // 0x10 is inside the PE header, not in a mapped section.
            Assert.False(GameInfo.TryReadImageBytes(exe, 0x10, 5, out data));
        }

        [Fact]
        public void DetectsTheReferenceViceCityBuild()
        {
            string exe = TestSupport.FindGameExecutable();
            if (exe == null)
                return; // no game on this machine (CI): nothing to detect

            GameInfo.DetectFrom(exe);

            Assert.Equal(GTAGame.ViceCity, GameInfo.Game);
            Assert.Equal(GTAVersion.ViceCity10en, GameInfo.Version);
            Assert.Equal(3088896L, GameInfo.FileSize);
            Assert.Equal(0x2F4042u, GameInfo.PeChecksum);
            Assert.Equal(0x614000u, GameInfo.PeSizeOfImage);
            Assert.True(GameInfo.IsFingerprintExact);
            Assert.True(GameInfo.IsRecognised);
        }

        [Fact]
        public void HookedFunctionsStartWithTheDocumentedBytes()
        {
            string exe = TestSupport.FindGameExecutable();
            if (exe == null)
                return;

            // Entry points of the nine hooked functions: 8 start with push reg (0x53),
            // InitialiseGame starts with push imm32 (0x68).
            int[] hooked =
            {
                0x4A5C40, 0x4A49E0, 0x4A4410, 0x44FED0, 0x450330,
                0x4A6190, 0x5566E0, 0x557320, 0x4A4850
            };

            foreach (int address in hooked)
            {
                byte[] bytes;
                bool read = GameInfo.TryReadImageBytes(exe, address, 5, out bytes);

                Assert.True(read, "could not read 0x" + address.ToString("X"));
                Assert.Equal(5, bytes.Length);
                Assert.True(bytes[0] == 0x53 || bytes[0] == 0x68,
                    "unexpected prologue at 0x" + address.ToString("X"));
            }

            // CTheScripts::IsPlayerOnAMission is polled, not hooked: cmp [abs], imm32.
            byte[] mission;
            Assert.True(GameInfo.TryReadImageBytes(exe, 0x44FE30, 6, out mission));
            Assert.Equal(0x83, mission[0]);
            Assert.Equal(0x3D, mission[1]);
        }

        [Fact]
        public void RecoilModesWrappersStartWithTheDocumentedBytes()
        {
            string exe = TestSupport.FindGameExecutable();
            if (exe == null)
                return;

            // CCamera::Find3rdPersonCamTargetVector: push ebx; push esi; push ebp; mov ebp, ecx.
            byte[] aim;
            Assert.True(GameInfo.TryReadImageBytes(exe, 0x46F890, 5, out aim));
            Assert.Equal(new byte[] { 0x53, 0x56, 0x55, 0x89, 0xCD }, aim);

            // CSprite2d::Draw(CRect, CRGBA, u1..v4): mov eax,[esp+4]; mov edx,[esp+8]; push ebx.
            byte[] sprite;
            Assert.True(GameInfo.TryReadImageBytes(exe, 0x5786A0, 9, out sprite));
            Assert.Equal(new byte[] { 0x8B, 0x44, 0x24, 0x04, 0x8B, 0x54, 0x24, 0x08, 0x53 }, sprite);
        }

        [Fact]
        public void PedPracticalWrappersStartWithTheDocumentedBytes()
        {
            string exe = TestSupport.FindGameExecutable();
            if (exe == null)
                return;

            var expected = new[]
            {
                new { Address = 0x521720, Bytes = new byte[] { 0x53, 0x89, 0xCB } },             // ClearObjective
                new { Address = 0x51C870, Bytes = new byte[] { 0x53, 0x89, 0xCB } },             // CanSeeEntity
                new { Address = 0x4FFE40, Bytes = new byte[] { 0x53, 0x8B, 0x5C, 0x24 } },       // AddWeaponModel
                new { Address = 0x4EF490, Bytes = new byte[] { 0x53, 0x56, 0x55, 0x89, 0xCD } }, // AttachPedToEntity
                new { Address = 0x5160E0, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // GetNearestDoor
                new { Address = 0x4FB820, Bytes = new byte[] { 0x53, 0x56, 0x55, 0x89, 0xCD } }, // SetFlee(CEntity*, int)
                new { Address = 0x525B20, Bytes = new byte[] { 0xD9, 0x05, 0x70, 0x41, 0x69 } }, // InflictDamage
                new { Address = 0x4EF8B0, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55, 0x89 } }, // WarpPedIntoCar
                new { Address = 0x4FF900, Bytes = new byte[] { 0x53, 0x8B, 0x5C, 0x24 } },       // SetCurrentWeapon(int)
            };

            foreach (var item in expected)
            {
                byte[] bytes;
                Assert.True(GameInfo.TryReadImageBytes(exe, item.Address, item.Bytes.Length, out bytes),
                    "could not read 0x" + item.Address.ToString("X"));
                Assert.Equal(item.Bytes, bytes);
            }
        }

        [Fact]
        public void VehiclePracticalWrappersStartWithTheDocumentedBytes()
        {
            string exe = TestSupport.FindGameExecutable();
            if (exe == null)
                return;

            var expected = new[]
            {
                new { Address = 0x5B8E60, Bytes = new byte[] { 0x53, 0x55, 0x89, 0xCD } },       // AddPassenger
                new { Address = 0x5B8370, Bytes = new byte[] { 0x89, 0xCA, 0x56, 0x57 } },       // CanPedEnterCar
                new { Address = 0x5B84F0, Bytes = new byte[] { 0x8D, 0x49, 0x24, 0xD9, 0x41 } }, // IsUpsideDown
                new { Address = 0x5B7A80, Bytes = new byte[] { 0x53, 0x55, 0x89, 0xCD } },       // ExtinguishCarFire
                new { Address = 0x588530, Bytes = new byte[] { 0x53, 0x55, 0x89, 0xCB } },       // CAutomobile::Fix
                new { Address = 0x5882F0, Bytes = new byte[] { 0x8A, 0x44, 0x24, 0x04 } },       // SetTaxiLight
                new { Address = 0x59B550, Bytes = new byte[] { 0xD9, 0x05, 0xEC, 0xA8, 0x69 } }, // VehicleDamage
                new { Address = 0x609F00, Bytes = new byte[] { 0x8A, 0x81, 0xFB, 0x01 } },       // CBike::Fix
                new { Address = 0x59F580, Bytes = new byte[] { 0xD9, 0xEE, 0xD9, 0x44, 0x24 } }, // CBoat::AddWakePoint
                new { Address = 0x5ABE20, Bytes = new byte[] { 0x53, 0x56, 0x89, 0xCB } },       // CHeli::SendDownSwat
                new { Address = 0x5B1FF0, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // CPlane::LoadPath
                new { Address = 0x5B2C60, Bytes = new byte[] { 0x83, 0xEC, 0x08, 0x89 } }        // CTrain::AddPassenger
            };

            foreach (var item in expected)
            {
                byte[] bytes;
                Assert.True(GameInfo.TryReadImageBytes(exe, item.Address, item.Bytes.Length, out bytes),
                    "could not read 0x" + item.Address.ToString("X"));
                Assert.Equal(item.Bytes, bytes);
            }

            // Virtual methods live in the CVehicle vtable at 0x69C9F4 (slot 19 = 0x69CA40).
            byte[] vtableEntry;
            Assert.True(GameInfo.TryReadImageBytes(exe, 0x69CA40, 4, out vtableEntry));
            Assert.Equal(new byte[] { 0xE0, 0x3D, 0x51, 0x00 }, vtableEntry);
        }

        [Fact]
        public void PlayerPracticalWrappersStartWithTheDocumentedBytes()
        {
            string exe = TestSupport.FindGameExecutable();
            if (exe == null)
                return;

            var expected = new[]
            {
                new { Address = 0x4BE870, Bytes = new byte[] { 0xC7, 0x01, 0x00, 0x00 } },       // CPlayerInfo::Clear
                new { Address = 0x4BCA90, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // CPlayerInfo::Process
                new { Address = 0x4BCA60, Bytes = new byte[] { 0x83, 0x79, 0x04, 0x00 } },       // IsPlayerInRemoteMode
                new { Address = 0x4BC800, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x83 } },       // SavePlayerInfo
                new { Address = 0x4BC2F0, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // FindClosestCarSectorList
                new { Address = 0x4BBEE0, Bytes = new byte[] { 0x80, 0xB9, 0xCC, 0x00 } },       // KillPlayer
                new { Address = 0x4BBC10, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x89 } },       // MakePlayerSafe
                new { Address = 0x4BBBC0, Bytes = new byte[] { 0x53, 0x55, 0x89, 0xCD } },       // BlowUpRCBuggy
                new { Address = 0x5383A0, Bytes = new byte[] { 0x8B, 0x4C, 0x24, 0x04 } },       // ReactivatePlayerPed
                new { Address = 0x531D20, Bytes = new byte[] { 0x83, 0xB9, 0x44, 0x02 } },       // DoStuffToGoOnFire
                new { Address = 0x532360, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // EvaluateTarget
                new { Address = 0x533030, Bytes = new byte[] { 0x89, 0xC8, 0x53, 0x56 } },       // FindWeaponLockOnTarget
                new { Address = 0x531FD0, Bytes = new byte[] { 0x53, 0x55, 0x89, 0xCD } },       // MakeObjectTargettable
                new { Address = 0x534890, Bytes = new byte[] { 0x53, 0x56, 0x89, 0xCB } }        // ProcessPlayerWeapon
            };

            foreach (var item in expected)
            {
                byte[] bytes;
                Assert.True(GameInfo.TryReadImageBytes(exe, item.Address, item.Bytes.Length, out bytes),
                    "could not read 0x" + item.Address.ToString("X"));
                Assert.Equal(item.Bytes, bytes);
            }
        }

        [Fact]
        public void ScriptsPracticalWrappersStartWithTheDocumentedBytes()
        {
            string exe = TestSupport.FindGameExecutable();
            if (exe == null)
                return;

            var expected = new[]
            {
                new { Address = 0x45EB10, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // CleanUpThisPed
                new { Address = 0x45EAD0, Bytes = new byte[] { 0x53, 0x8B, 0x5C, 0x24 } },       // CleanUpThisVehicle
                new { Address = 0x45EA80, Bytes = new byte[] { 0x8B, 0x4C, 0x24, 0x04 } },       // CleanUpThisObject
                new { Address = 0x45F180, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // ClearSpaceForMissionEntity
                new { Address = 0x44FED0, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // Process
                new { Address = 0x458E50, Bytes = new byte[] { 0x53, 0x56, 0x31, 0xDB } },       // DrawScriptSpheres
                new { Address = 0x458CC0, Bytes = new byte[] { 0x53, 0x55, 0x31, 0xDB } },       // UndoBuildingSwaps
                new { Address = 0x458C90, Bytes = new byte[] { 0x31, 0xC9, 0x53, 0x0F } },       // UndoEntityInvisibility
                new { Address = 0x45E820, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // UpdateObjectIndices
                new { Address = 0x450C80, Bytes = new byte[] { 0x53, 0x31, 0xDB, 0x56 } },       // RemoveScriptTextureDictionary
                new { Address = 0x44FE60, Bytes = new byte[] { 0x53, 0x8B, 0x1D, 0xDC } },       // StartTestScript
                new { Address = 0x450CF0, Bytes = new byte[] { 0x89, 0xCA, 0x56, 0xBE } },       // CRunningScript::Init
                new { Address = 0x451010, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // CollectParameters
                new { Address = 0x463F00, Bytes = new byte[] { 0x80, 0xB9, 0x82, 0x00 } },       // UpdateCompareFlag
                new { Address = 0x4DDB80, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // CTheZones::CreateZone
                new { Address = 0x4DD4A0, Bytes = new byte[] { 0x55, 0x66, 0xFF, 0x05 } },       // FindNextZoneByLabel
                new { Address = 0x4DDFA0, Bytes = new byte[] { 0xD9, 0xEE, 0x31, 0xC0 } },       // CTheZones::Init
                new { Address = 0x4DCC30, Bytes = new byte[] { 0x0F, 0xB7, 0x44, 0x24 } }        // SetPedGroup
            };

            foreach (var item in expected)
            {
                byte[] bytes;
                Assert.True(GameInfo.TryReadImageBytes(exe, item.Address, item.Bytes.Length, out bytes),
                    "could not read 0x" + item.Address.ToString("X"));
                Assert.Equal(item.Bytes, bytes);
            }
        }

        [Fact]
        public void HudPracticalWrappersStartWithTheDocumentedBytes()
        {
            string exe = TestSupport.FindGameExecutable();
            if (exe == null)
                return;

            var expected = new[]
            {
                new { Address = 0x557320, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // CHud::Draw
                new { Address = 0x55BD20, Bytes = new byte[] { 0x53, 0x55, 0x83, 0xEC } },       // DrawFadeState
                new { Address = 0x55C200, Bytes = new byte[] { 0x31, 0xC0, 0x53, 0x0F } },       // GetRidOfAllHudMessages
                new { Address = 0x55BFB0, Bytes = new byte[] { 0x83, 0x3D, 0xCC, 0xDB } },       // IsHelpMessageBeingDisplayed
                new { Address = 0x5565B0, Bytes = new byte[] { 0x8B, 0x54, 0x24, 0x08 } },       // SetBigMessage
                new { Address = 0x55BFC0, Bytes = new byte[] { 0x80, 0x3D, 0xF6, 0x0A } },       // SetHelpMessage
                new { Address = 0x5566A0, Bytes = new byte[] { 0x31, 0xC9, 0x53, 0x8B } },       // SetMessage
                new { Address = 0x55BFA0, Bytes = new byte[] { 0x8B, 0x44, 0x24, 0x04 } },       // SetVehicleName (store ptr)
                new { Address = 0x55C1F0, Bytes = new byte[] { 0x8B, 0x44, 0x24, 0x04 } },       // SetZoneName (store ptr)
                new { Address = 0x55C7F0, Bytes = new byte[] { 0x53, 0x31, 0xDB, 0x55 } }        // Shutdown
            };

            foreach (var item in expected)
            {
                byte[] bytes;
                Assert.True(GameInfo.TryReadImageBytes(exe, item.Address, item.Bytes.Length, out bytes),
                    "could not read 0x" + item.Address.ToString("X"));
                Assert.Equal(item.Bytes, bytes);
            }
        }

        [Fact]
        public void PhysicsMatrixAndWeaponWrappersStartWithTheDocumentedBytes()
        {
            string exe = TestSupport.FindGameExecutable();
            if (exe == null)
                return;

            var expected = new[]
            {
                new { Address = 0x4B39F0, Bytes = new byte[] { 0x53, 0x56, 0x89, 0xCB } },       // ApplyFriction(phys,...)
                new { Address = 0x4B5200, Bytes = new byte[] { 0x53, 0x56, 0x89, 0xCB } },       // ApplyFriction(float,...)
                new { Address = 0x4B8EC0, Bytes = new byte[] { 0x53, 0x56, 0x89, 0xCB } },       // ApplyTurnSpeed
                new { Address = 0x4B9010, Bytes = new byte[] { 0x8A, 0x41, 0x51, 0x53 } },       // GetHasCollidedWith
                new { Address = 0x4B9450, Bytes = new byte[] { 0x53, 0x89, 0xCB, 0x8A } },       // CheckCollision
                new { Address = 0x4BAC70, Bytes = new byte[] { 0x8A, 0x81, 0x1B, 0x01 } },       // ApplyMoveSpeed
                new { Address = 0x4BACC0, Bytes = new byte[] { 0x53, 0x56, 0x89, 0xCB } },       // ApplyTurnForce
                new { Address = 0x4BADC0, Bytes = new byte[] { 0x89, 0xC8, 0x56, 0x57 } },       // ApplyMoveForce
                new { Address = 0x4BAE30, Bytes = new byte[] { 0x53, 0x89, 0xCB, 0x8B } },       // RemoveFromMovingList
                new { Address = 0x4BAE90, Bytes = new byte[] { 0x53, 0x89, 0xCB, 0x8A } },       // AddToMovingList
                new { Address = 0x4BAEE0, Bytes = new byte[] { 0x53, 0x56, 0x57, 0x55 } },       // RemoveAndAdd
                new { Address = 0x4DE960, Bytes = new byte[] { 0x89, 0xC8, 0x53, 0xD9 } },       // CopyToRwMatrix
                new { Address = 0x4DF970, Bytes = new byte[] { 0x8B, 0x41, 0x40, 0xD9 } },       // CMatrix::Update
                new { Address = 0x4DF9E0, Bytes = new byte[] { 0x53, 0x89, 0xCB, 0x8B } },       // CMatrix::Detach
                new { Address = 0x4DFA40, Bytes = new byte[] { 0x53, 0x89, 0xCB, 0x8B } },       // CMatrix::Attach
                new { Address = 0x5D5170, Bytes = new byte[] { 0x8B, 0x44, 0x24, 0x04 } }        // FindWeaponFireType
            };

            foreach (var item in expected)
            {
                byte[] bytes;
                Assert.True(GameInfo.TryReadImageBytes(exe, item.Address, item.Bytes.Length, out bytes),
                    "could not read 0x" + item.Address.ToString("X"));
                Assert.Equal(item.Bytes, bytes);
            }

            // CPhysical::ProcessEntityCollision is virtual slot 17 (0x69C9F4 + 17*4): 0x4AF240.
            byte[] processCollision;
            Assert.True(GameInfo.TryReadImageBytes(exe, 0x69CA38, 4, out processCollision));
            Assert.Equal(new byte[] { 0x40, 0xF2, 0x4A, 0x00 }, processCollision);
        }
    }
}

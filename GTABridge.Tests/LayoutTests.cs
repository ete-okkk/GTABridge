using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using GTABridge;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Sizes and field offsets of the native structures. These are the values that come
    /// from plugin-sdk and from the VC 1.0 EN disassembly; if one of them drifts, every
    /// read of the game's memory reads the wrong field. This is the check that has to go
    /// red in CI when somebody "fixes" a layout.
    /// </summary>
    public class LayoutTests
    {
        /// <summary>Documented size of each wrapped structure (see AGENTS.md, Phase E).</summary>
        private static readonly Dictionary<Type, uint> ExpectedSizes = new Dictionary<Type, uint>
        {
            // Base math and small helpers.
            { typeof(CQuaternion), 0x10 },
            { typeof(tTransmissionGear), 0xC },

            // Input.
            { typeof(CControllerState), 0x2A },
            { typeof(CMouseControllerState), 0x10 },
            { typeof(CMousePointerStateHelper), 0x02 },

            // Collision (the headers of plugin-sdk VC are wrong here on purpose: these are
            // the sizes the binary really uses).
            { typeof(CSphere), 0x10 },
            { typeof(CColSphere), 0x14 },
            { typeof(CBox), 0x18 },
            { typeof(CColBox), 0x1C },
            { typeof(CColLine), 0x1C },
            { typeof(CColPoint), 0x28 },

            // Paths and routes.
            { typeof(CPathNode), 0x14 },
            { typeof(CRouteNode), 0x10 },

            // Vehicles.
            { typeof(CAutoPilot), 0x74 },
            { typeof(CWheel), 0x28 },
            { typeof(CDoor), 0x24 },
            { typeof(CCarGenerator), 0x2C },
            { typeof(cTransmission), 0x60 },
            { typeof(tHandlingData), 0xDC },
            { typeof(tBikeHandlingData), 0x40 },
            { typeof(tBoatHandlingData), 0x3C },
            { typeof(tFlyingHandlingData), 0x4C },
            { typeof(cHandlingDataMgr), 0x61FC },

            // Ped / gameplay.
            { typeof(CDamageManager), 0x18 },
            { typeof(CGangs), 0x18 },
            { typeof(CBulletInfo), 0x2C },
            { typeof(CShotInfo), 0x2C },
            { typeof(CPointLight), 0x2C },
            { typeof(CFire), 0x30 },
            { typeof(tPickupMessage), 0x1C },
            { typeof(CPedAttractor), 0x64 },
            { typeof(CPedAttractorManager), 0x54 },
            { typeof(CPedIK), 0x28 },

            // World / zones.
            { typeof(CZone), 0x38 },
            { typeof(CSector), 0x28 },
            { typeof(CDirectory), 0x0C },
            { typeof(CStreamingInfo), 0x14 },

            // Containers.
            { typeof(CPool), 0x10 },
            { typeof(CPtrNode), 0x0C },
            { typeof(CPtrList), 0x04 },
            { typeof(CEntryInfoNode), 0x14 },
            { typeof(CEntryInfoList), 0x04 },

            // Rendering / effects.
            { typeof(C3dMarker), 0x78 },
            { typeof(CBulletTrace), 0x2C },
            { typeof(CRegisteredMotionBlurStreak), 0x54 },
            { typeof(CWeaponEffects), 0x1C },
            { typeof(CWaterCannon), 0x19C },
            { typeof(CStinger), 0x234 },
            { typeof(CParticle), 0x58 },
            { typeof(tParticleSystemData), 0x94 },
            { typeof(CShadowCamera), 0x08 },

            // Front-end / system.
            { typeof(CMenuManager), 0x684 },
            { typeof(CPhone), 0x34 },
            { typeof(CPhoneInfo), 0xA30 },
            { typeof(COnscreenTimer), 0xF4 },
            { typeof(CCurrentVehicle), 0x04 },
            { typeof(cSampleManager), 0x30D08 },
            { typeof(CControllerConfigManager), 0x158C },
            { typeof(C_PcSave), 0x04 },

            // Animation / cutscene.
            { typeof(AnimBlendFrameData), 0x18 },
            { typeof(AnimAssociationData), 0x2C },
            { typeof(CAnimationStyleDescriptor), 0x18 },
            { typeof(CAnimBlendAssocGroup), 0x14 },
            { typeof(CAnimBlendClumpData), 0x14 },

            // Buildings / peds.
            { typeof(CBuilding), 0x64 },
            { typeof(CTreadable), 0x64 },
            { typeof(CDummy), 0x68 },
            { typeof(CDummyObject), 0x68 },
            { typeof(CCopPed), 0x62C },
            { typeof(CEmergencyPed), 0x60C },
            { typeof(CCutsceneObject), 0x1A0 },
            { typeof(cBuoyancy), 0xCC },
        };

        /// <summary>Blittable structs: Marshal.SizeOf must agree with the native size.</summary>
        private static readonly Type[] Blittable = new Type[]
        {
            typeof(CControllerState), typeof(CColSphere), typeof(CColBox), typeof(CColLine),
            typeof(CColPoint), typeof(CSphere), typeof(CBox), typeof(CPathNode), typeof(CRouteNode),
            typeof(tTransmissionGear), typeof(tBikeHandlingData),
            typeof(tBoatHandlingData), typeof(tFlyingHandlingData),
        };

        [Fact]
        public void DeclaredSizesMatchTheGame()
        {
            var mismatches = new List<string>();

            foreach (KeyValuePair<Type, uint> pair in ExpectedSizes)
            {
                FieldInfo field = pair.Key.GetField("_Size", BindingFlags.Public | BindingFlags.Static);
                if (field == null)
                {
                    mismatches.Add(pair.Key.Name + ": no _Size constant");
                    continue;
                }

                uint actual;
                try { actual = Convert.ToUInt32(field.GetRawConstantValue()); }
                catch (Exception ex) { mismatches.Add(pair.Key.Name + ": " + ex.Message); continue; }

                if (actual != pair.Value)
                    mismatches.Add(string.Format("{0}: expected 0x{1:X}, declared 0x{2:X}",
                        pair.Key.Name, pair.Value, actual));
            }

            Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
        }

        [Fact]
        public void BlittableStructsHaveTheNativeSize()
        {
            var mismatches = new List<string>();

            foreach (Type type in Blittable)
            {
                uint native = Convert.ToUInt32(type.GetField("_Size", BindingFlags.Public | BindingFlags.Static)
                    .GetRawConstantValue());
                int marshalled = Marshal.SizeOf(type);

                if (native != marshalled)
                    mismatches.Add(string.Format("{0}: native 0x{1:X}, Marshal.SizeOf 0x{2:X}",
                        type.Name, native, marshalled));
            }

            Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
        }

        [Fact]
        public void KeyFieldOffsetsAreWhereTheBinaryReadsThem()
        {
            // CColSphere/CColBox: the plugin-sdk VC header says 0x10/0x18 and no material;
            // the binary writes material at 0x10/0x18 and flags at 0x11/0x19.
            Assert.Equal(0x00, Marshal.OffsetOf(typeof(CColSphere), "m_vecCenter").ToInt32());
            Assert.Equal(0x0C, Marshal.OffsetOf(typeof(CColSphere), "m_fRadius").ToInt32());
            Assert.Equal(0x10, Marshal.OffsetOf(typeof(CColSphere), "m_nMaterial").ToInt32());
            Assert.Equal(0x11, Marshal.OffsetOf(typeof(CColSphere), "m_nFlags").ToInt32());

            Assert.Equal(0x18, Marshal.OffsetOf(typeof(CColBox), "m_nMaterial").ToInt32());
            Assert.Equal(0x19, Marshal.OffsetOf(typeof(CColBox), "m_nFlags").ToInt32());

            Assert.Equal(0x10, Marshal.OffsetOf(typeof(CColPoint), "m_vNormal").ToInt32());
            Assert.Equal(0x20, Marshal.OffsetOf(typeof(CColPoint), "m_nSurfaceTypeA").ToInt32());
            Assert.Equal(0x24, Marshal.OffsetOf(typeof(CColPoint), "field_24").ToInt32());

            Assert.Equal(0x10, Marshal.OffsetOf(typeof(CColLine), "m_vEnd").ToInt32());

            // Pad position in the path node is packed in shorts (w / 8 in the game).
            Assert.Equal(0x04, Marshal.OffsetOf(typeof(CPathNode), "m_wPosX").ToInt32());
            Assert.Equal(0x08, Marshal.OffsetOf(typeof(CPathNode), "m_wPosZ").ToInt32());
        }

        [Fact]
        public void InputStructuresKeepTheDocumentedLayout()
        {
            Assert.Equal(42, Marshal.SizeOf(typeof(CControllerState)));
            Assert.Equal(0x114u, CPad._Size);
            Assert.Equal(0x270u, CKeyboardState._Size);

            // Every field is a short and the struct is packed to 1: no padding anywhere.
            Assert.Equal(0, Marshal.OffsetOf(typeof(CControllerState), "LeftStickX").ToInt32());
            Assert.Equal(2, Marshal.OffsetOf(typeof(CControllerState), "LeftStickY").ToInt32());
            Assert.Equal(32, Marshal.OffsetOf(typeof(CControllerState), "ButtonCross").ToInt32());
        }

        [Fact]
        public void MathStructsAreTwelveBytes()
        {
            Assert.Equal(0x0C, Marshal.SizeOf(typeof(CVector)));
            Assert.Equal(0x08, Marshal.SizeOf(typeof(CVector2D)));
            Assert.Equal(0x04, Marshal.SizeOf(typeof(CRGBA)));
            Assert.Equal(0x10, Marshal.SizeOf(typeof(CRect)));
        }
    }
}

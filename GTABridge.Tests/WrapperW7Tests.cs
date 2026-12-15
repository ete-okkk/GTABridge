using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Reflection surface and pure guard checks for the W7 wrappers (camera, animation,
    /// radar, placeable, file loader, clump model info and the small geometry/input/weapon
    /// helpers). Native calls stay for in-game verification; outside the game every new
    /// entry point must reject invalid arguments or unavailable game memory without crashing.
    /// </summary>
    public class WrapperW7Tests
    {
        private static void AssertInstanceMethods(Type type, params string[] names)
        {
            foreach (string name in names)
                Assert.True(type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Any(m => m.Name == name), type.Name + "." + name + " is missing");
        }

        private static void AssertStaticMethods(Type type, params string[] names)
        {
            foreach (string name in names)
                Assert.True(type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Any(m => m.Name == name), type.Name + "." + name + " is missing");
        }

        [Fact]
        public void W7SurfaceIsPublic()
        {
            AssertInstanceMethods(typeof(CCamera),
                "AvoidTheGeometry", "CalculateDerivedValues", "CamControl", "DeleteCutSceneCamDataMemory",
                "DrawBordersForWideScreen", "FinishCutscene", "GetCutSceneFinishTime", "GetLookDirection",
                "GetLookingForwardFirstPerson", "GetLookingLRBFirstPerson", "GetPositionAlongSpline",
                "Get_Just_Switched_Status", "IsItTimeForNewcam", "ProcessFade", "ProcessMusicFade",
                "ProcessObbeCinemaCameraCar", "ProcessObbeCinemaCameraHeli", "ProcessObbeCinemaCameraPed",
                "RenderMotionBlur", "SetCamCutSceneOffSet", "SetCamPositionForFixedMode",
                "SetCameraDirectlyBehindForFollowPed_CamOnAString",
                "SetCameraDirectlyInFrontForFollowPed_CamOnAString", "SetMotionBlurAlpha",
                "SetNearClipScript", "SetParametersForScriptInterpolation", "SetRwCamera",
                "SetZoomValueCamStringScript", "SetZoomValueFollowPedScript", "StartTransition",
                "StartTransitionWhenNotFinishedInter", "StoreValuesDuringInterPol", "TakeControl",
                "TakeControlNoEntity", "TakeControlWithSpline", "TryToStartNewCamMode",
                "UpdateSoundDistances", "UpdateTargetEntity");
            AssertStaticMethods(typeof(CCamera),
                "DontProcessObbeCinemaCamera", "GetArrPosForVehicleType", "LoadPathSplines");

            AssertStaticMethods(typeof(CAnimManager),
                "GetNumRefsToAnimBlock", "RemoveAnimBlockRefWithoutDelete", "RemoveAnimBlockRef",
                "AddAnimBlockRef", "RemoveAnimBlock", "RemoveLastAnimFile", "LoadAnimFile",
                "RegisterAnimBlock", "CreateAnimAssocGroups", "LoadAnimFiles", "GetAnimGroupName",
                "GetAnimation", "RemoveFromUncompressedCache", "UncompressAnimation", "Shutdown",
                "Initialise");

            AssertStaticMethods(typeof(CRadar),
                "DrawCoordBlip", "DrawEntityBlip", "DrawLegend", "DrawRadarMask", "DrawRadarSection",
                "DrawRadarSprite", "DrawRotatingRadarSprite", "DrawYouAreHereSprite",
                "GetActualBlipArrayIndex", "GetNewUniqueBlipIndex", "InitFrontEndMap",
                "LoadAllRadarBlips", "SaveAllRadarBlips", "SetRadarMarkerState",
                "TransformRealWorldToTexCoordSpace");

            AssertInstanceMethods(typeof(CPlaceable),
                "IsWithinArea", "SetOrientation", "GetOrientation", "GetMatrix");
            AssertStaticMethods(typeof(CFileLoader),
                "LoadTexDictionary", "SaveTexDictionary", "AddTexDictionaries", "DestroyTexDictionary");
            AssertStaticMethods(typeof(CClumpModelInfo), "GetFrameFromName");
            AssertStaticMethods(typeof(CPad),
                "DoCheats", "EditCodesForControls");
            AssertInstanceMethods(typeof(CPad), "ReconcileTwoControllersInput");
            Assert.True(typeof(CPad).GetProperty("KeyBoardCheatString",
                BindingFlags.Public | BindingFlags.Static) != null);
            AssertStaticMethods(typeof(CWeapon),
                "MakePedsJumpAtShot", "BlowUpExplosiveThings", "CheckForShootingVehicleOccupant");
            AssertInstanceMethods(typeof(CKeyboardState), "Clear");
        }

        [Fact]
        public void StructHelpersWorkWithoutTheGame()
        {
            var box = new CBox();
            box.Set(new CVector(1, 2, 3), new CVector(4, 5, 6));
            Assert.Equal(new CVector(1, 2, 3), box.m_vecMin);
            Assert.Equal(new CVector(4, 5, 6), box.m_vecMax);

            var sphere = new CSphere();
            sphere.Set(2.5f, new CVector(7, 8, 9));
            Assert.Equal(2.5f, sphere.m_fRadius);
            Assert.Equal(new CVector(7, 8, 9), sphere.m_vecCenter);

            var colSphere = new CColSphere();
            colSphere.Set(1.25f, new CVector(-1, -2, -3), 7, 2);
            Assert.Equal(1.25f, colSphere.m_fRadius);
            Assert.Equal(new CVector(-1, -2, -3), colSphere.m_vecCenter);
            Assert.Equal((byte)7, colSphere.m_nMaterial);
            Assert.Equal((byte)2, colSphere.m_nFlags);

            var colBox = new CColBox();
            colBox.Set(new CVector(0, 1, 2), new CVector(3, 4, 5), 9, 4);
            Assert.Equal(new CVector(0, 1, 2), colBox.m_vecMin);
            Assert.Equal(new CVector(3, 4, 5), colBox.m_vecMax);
            Assert.Equal((byte)9, colBox.m_nMaterial);
            Assert.Equal((byte)4, colBox.m_nFlags);
            var copy = new CColBox();
            copy.CopyFrom(colBox);
            Assert.Equal(colBox, copy);
        }

        [Fact]
        public void QuaternionAliasesAndKeyboardClearWorkOutsideTheGame()
        {
            IntPtr qBuf = Marshal.AllocHGlobal(0x10);
            IntPtr mBuf = Marshal.AllocHGlobal(0x40); // enough for RwMatrixTag header writes
            try
            {
                for (int i = 0; i < 0x10; i++) Marshal.WriteByte(qBuf, i, 0);
                for (int i = 0; i < 0x40; i++) Marshal.WriteByte(mBuf, i, 0);
                var quat = new CQuaternion(qBuf);
                // Managed math and aliases (reflection surface above); native Set/Get stay in game.
                quat.imag = new CVector(0f, 0f, (float)Math.Sin(0.5));
                quat.real = (float)Math.Cos(0.5);
                CVector axis;
                float angle;
                quat.Get(out axis, out angle);
                Assert.Equal(1f, angle, 4);
                Assert.Equal(1f, axis.Z, 4);
                quat.Normalise();
                Assert.Equal((float)Math.Cos(0.5), quat.real, 4);
            }
            finally
            {
                Marshal.FreeHGlobal(qBuf);
                Marshal.FreeHGlobal(mBuf);
            }

            IntPtr kb = Marshal.AllocHGlobal(0x270);
            try
            {
                for (int i = 0; i < 0x270; i++) Marshal.WriteByte(kb, i, 0x5A);
                var state = new CKeyboardState(kb);
                Assert.True(state.IsKeyDown(0x41));
                state.Clear();
                Assert.False(state.HasAnyKeyDown());
                Assert.Equal(0, Marshal.ReadByte(kb, 0x26F));
                new CKeyboardState(IntPtr.Zero).Clear(); // no crash on null
            }
            finally
            {
                Marshal.FreeHGlobal(kb);
            }
        }

        [Fact]
        public void PlaceableOrientationAndGuards()
        {
            var invalid = new CPlaceable(IntPtr.Zero);
            Assert.False(invalid.IsWithinArea(0, 0, 0, 1, 1, 1));
            Assert.False(invalid.IsWithinArea(0, 0, 1, 1));
            invalid.SetOrientation(1, 2, 3);
            invalid.GetOrientation(out float ix, out float iy, out float iz);
            Assert.Equal(0f, ix);
            Assert.Equal(0f, iy);
            Assert.Equal(0f, iz);
            Assert.Same(invalid, invalid.GetMatrix());

            IntPtr buffer = Marshal.AllocHGlobal(0x48);
            try
            {
                for (int i = 0; i < 0x48; i++) Marshal.WriteByte(buffer, i, 0);
                var placeable = new CPlaceable(buffer) { BaseAddress = buffer.ToInt32() };
                double angle = 0.3;
                Memory.WriteVector(buffer.ToInt32() + 0x00, new CVector(1, 0, 0));
                Memory.WriteVector(buffer.ToInt32() + 0x10,
                    new CVector(0, (float)Math.Cos(angle), (float)Math.Sin(angle)));
                Memory.WriteVector(buffer.ToInt32() + 0x20, new CVector(0, 0, (float)Math.Cos(angle)));
                Memory.WriteVector(buffer.ToInt32() + 0x30, new CVector(10, 20, 30));

                placeable.GetOrientation(out float x, out float y, out float z);
                Assert.InRange(x, 0.29f, 0.31f);
                Assert.Equal(0f, y, 5);
                Assert.Equal(0f, z, 5);

                // Outside the game the native rotation is not available, but SetOrientation must
                // still preserve the position and reject non-finite input.
                placeable.SetOrientation(float.NaN, 0, 0);
                Assert.Equal(new CVector(10, 20, 30), placeable.GetPosition());
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        [Fact]
        public void CameraGuardsReturnDefaultsWithoutTheGame()
        {
            var cam = new CCamera(IntPtr.Zero);
            CVector a = new CVector(1, 2, 3), b = new CVector(4, 5, 6), c = new CVector(7, 8, 9);
            float fov = 5f;
            cam.AvoidTheGeometry(ref a, ref b, ref c, 1f);
            cam.CalculateDerivedValues();
            cam.CamControl();
            cam.DeleteCutSceneCamDataMemory();
            CCamera.DontProcessObbeCinemaCamera();
            cam.DrawBordersForWideScreen();
            cam.FinishCutscene();
            Assert.False(CCamera.GetArrPosForVehicleType(0, out int arrPos));
            Assert.Equal(0, arrPos);
            Assert.Equal(0, cam.GetCutSceneFinishTime());
            Assert.Equal(0, cam.GetLookDirection());
            Assert.False(cam.GetLookingForwardFirstPerson());
            Assert.False(cam.GetLookingLRBFirstPerson());
            Assert.Equal(0f, cam.GetPositionAlongSpline());
            Assert.False(cam.Get_Just_Switched_Status());
            Assert.False(cam.IsItTimeForNewcam(0, 0));
            CCamera.LoadPathSplines(0);
            cam.ProcessFade();
            cam.ProcessMusicFade();
            cam.ProcessObbeCinemaCameraCar();
            cam.ProcessObbeCinemaCameraHeli();
            cam.ProcessObbeCinemaCameraPed();
            cam.RenderMotionBlur();
            cam.SetCamCutSceneOffSet(ref a);
            cam.SetCamPositionForFixedMode(ref a, ref b);
            cam.SetCameraDirectlyBehindForFollowPed_CamOnAString();
            cam.SetCameraDirectlyInFrontForFollowPed_CamOnAString();
            cam.SetMotionBlurAlpha(10);
            cam.SetNearClipScript(0.5f);
            cam.SetParametersForScriptInterpolation(0.1f, 0.2f, 100u);
            cam.SetRwCamera(IntPtr.Zero);
            cam.SetZoomValueCamStringScript(1);
            cam.SetZoomValueFollowPedScript(1);
            cam.StartTransition(1);
            cam.StartTransitionWhenNotFinishedInter(1);
            cam.StoreValuesDuringInterPol(ref a, ref b, ref c, ref fov);
            Assert.Equal(default(CVector), a);
            Assert.Equal(0f, fov);
            cam.TakeControl(null, 0, 0, 0);
            cam.TakeControlNoEntity(ref a, 0, 0);
            cam.TakeControlWithSpline(0);
            Assert.False(cam.TryToStartNewCamMode(0));
            cam.UpdateSoundDistances();
            cam.UpdateTargetEntity();
        }

        [Fact]
        public void AnimManagerGuardsAreInertWithoutTheGame()
        {
            Assert.Equal(0, CAnimManager.GetNumRefsToAnimBlock(-1));
            Assert.Equal(0, CAnimManager.GetNumRefsToAnimBlock(0));
            CAnimManager.RemoveAnimBlockRefWithoutDelete(-1);
            CAnimManager.RemoveAnimBlockRef(0);
            CAnimManager.AddAnimBlockRef(-1);
            CAnimManager.RemoveAnimBlock(0);
            CAnimManager.RemoveLastAnimFile();
            CAnimManager.LoadAnimFile(IntPtr.Zero, true);
            Assert.Equal(-1, CAnimManager.RegisterAnimBlock(null));
            Assert.Equal(-1, CAnimManager.RegisterAnimBlock(""));
            Assert.Equal(-1, CAnimManager.RegisterAnimBlock("PED"));
            CAnimManager.CreateAnimAssocGroups();
            CAnimManager.LoadAnimFiles();
            Assert.Null(CAnimManager.GetAnimGroupName(-1));
            Assert.Null(CAnimManager.GetAnimGroupName(CAnimManager.NumAnimAssocDefinitions));
            Assert.Equal(IntPtr.Zero, CAnimManager.GetAnimation(null, null));
            Assert.Equal(IntPtr.Zero, CAnimManager.GetAnimation("", new CAnimBlock(1)));
            Assert.Equal(IntPtr.Zero, CAnimManager.GetAnimation("idle", null));
            CAnimManager.RemoveFromUncompressedCache(IntPtr.Zero);
            CAnimManager.UncompressAnimation(IntPtr.Zero);
            CAnimManager.Shutdown();
            CAnimManager.Initialise();
        }

        [Fact]
        public void RadarPureHelpersAndGuards()
        {
            Assert.Equal(-1, CRadar.GetActualBlipArrayIndex(-1));
            Assert.Equal(-1, CRadar.GetActualBlipArrayIndex(0));
            Assert.Equal(-1, CRadar.GetNewUniqueBlipIndex(-1));
            Assert.Equal(-1, CRadar.GetNewUniqueBlipIndex(0x4B));

            CVector2D result;
            CRadar.TransformRealWorldToTexCoordSpace(out result, new CVector2D(0, 0), 4, 4);
            Assert.Equal(0f, result.X, 4);
            Assert.Equal(0f, result.Y, 4);
            CRadar.TransformRealWorldToTexCoordSpace(out result, new CVector2D(250, -250), 4, 4);
            Assert.Equal(0.5f, result.X, 4);
            Assert.Equal(0.5f, result.Y, 4);

            CRadar.DrawCoordBlip(0);
            CRadar.DrawEntityBlip(0);
            CRadar.DrawLegend(0, 0, 0);
            CRadar.DrawRadarMask();
            CRadar.DrawRadarSection(0, 0);
            CRadar.DrawRadarSprite(0, 0, 0, 255);
            CRadar.DrawRotatingRadarSprite((CSprite2d)null, 0, 0, 0, 255);
            CRadar.DrawRotatingRadarSprite(IntPtr.Zero, 0, 0, 0, 255);
            CRadar.DrawYouAreHereSprite(0, 0);
            CRadar.InitFrontEndMap();
            CRadar.SetRadarMarkerState(-1, 1);
            CRadar.SetRadarMarkerState(0, 1);
            CRadar.LoadAllRadarBlips(IntPtr.Zero, 0);
            uint size = 0;
            CRadar.SaveAllRadarBlips(IntPtr.Zero, ref size);
        }

        [Fact]
        public void FileLoaderClumpPadAndWeaponGuards()
        {
            Assert.Equal(IntPtr.Zero, CFileLoader.LoadTexDictionary(null));
            Assert.Equal(IntPtr.Zero, CFileLoader.LoadTexDictionary(""));
            Assert.Equal(IntPtr.Zero, CFileLoader.LoadTexDictionary("missing.txd"));
            CFileLoader.SaveTexDictionary(IntPtr.Zero, "x.txd");
            CFileLoader.SaveTexDictionary((IntPtr)1, "");
            CFileLoader.AddTexDictionaries(IntPtr.Zero, IntPtr.Zero);
            CFileLoader.DestroyTexDictionary(IntPtr.Zero);

            Assert.Equal(IntPtr.Zero, CClumpModelInfo.GetFrameFromName(IntPtr.Zero, "Root"));
            Assert.Equal(IntPtr.Zero, CClumpModelInfo.GetFrameFromName((IntPtr)1, null));
            Assert.Equal(IntPtr.Zero, CClumpModelInfo.GetFrameFromName((IntPtr)1, ""));

            CPad.DoCheats();
            CPad.EditCodesForControls(IntPtr.Zero, 0);
            Assert.Equal(string.Empty, CPad.KeyBoardCheatString);
            CPad.KeyBoardCheatString = "x";
            var pad = new CPad(IntPtr.Zero);
            CControllerState c1 = default(CControllerState), c2 = default(CControllerState);
            CControllerState merged = pad.ReconcileTwoControllersInput(ref c1, ref c2);
            Assert.False(merged.CheckForInput());

            CVector start = default(CVector), end = default(CVector);
            CWeapon.MakePedsJumpAtShot(null, ref start, ref end);
            CWeapon.BlowUpExplosiveThings(null);
            IntPtr entityPtr = IntPtr.Zero;
            CColPoint point = default(CColPoint);
            CWeapon.CheckForShootingVehicleOccupant(ref entityPtr, ref point, eWeaponType.WEAPONTYPE_PISTOL,
                ref start, ref end);
        }
    }
}

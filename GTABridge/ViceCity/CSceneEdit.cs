using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CSceneEdit wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Editor de escenas (movie maker). Direcciones verificadas contra plugin-sdk (CSceneEdit.h/.cpp)
    /// y el binario (<c>Update</c> 0x606270 comprueba <c>m_bEditOn</c>@0xA10B2D;
    /// <c>SelectWeapon</c> 0x6032E0 usa <c>m_nWeaponType</c>@0xA10A6E).
    /// </summary>
    public static class CSceneEdit
    {
        public const int Actor2SelectedAddress = 0xA10B24;
        public const int ActorSelectedAddress = 0xA10B9D;
        public const int CameraFollowActorAddress = 0xA0D008;
        public const int CommandActiveAddress = 0xA10B39;
        public const int DrawGotoArrowAddress = 0xA10B8B;
        public const int EditOnAddress = 0xA10B2D;
        public const int RecordingAddress = 0xA10AB9;
        public const int VehicleSelectedAddress = 0xA10B65;
        public const int ActorAddress = 0xA10A52;
        public const int Actor2Address = 0xA10986;
        public const int CurrentActorAddress = 0xA10A4E;
        public const int CurrentCommandAddress = 0xA10A50;
        public const int CurrentMovieCommandAddress = 0xA10974;
        public const int CurrentVehicleAddress = 0xA10A6C;
        public const int NumActorsAddress = 0xA10A56;
        public const int NumMovieCommandsAddress = 0xA1093A;
        public const int NumVehiclesAddress = 0xA1097C;
        public const int PedModelIdAddress = 0x9786B8;
        public const int VehicleAddress = 0xA10AAE;
        public const int Vehicle2Address = 0xA10AA6;
        public const int VehicleModelIdAddress = 0x9B6CE0;
        public const int WeaponTypeAddress = 0xA10A6E;
        public const int CamHeadingAddress = 0xA0FC60;      // CVector[]
        public const int CurrentPositionAddress = 0xA0FD60; // CVector[]
        public const int GotoPositionAddress = 0xA1091C;    // CVector[]
        public const int ActorsAddress = 0x94DD1C;          // CPed*[5]
        public const int VehiclesAddress = 0x9B6E3C;        // CVehicle*[5]
        public const int MovieAddress = 0x7F9C98;           // CMovie[20]

        public static bool Actor2Selected { get => Memory.Read1bBool(Actor2SelectedAddress); set => Memory.Write1bBool(Actor2SelectedAddress, value); }
        public static bool ActorSelected { get => Memory.Read1bBool(ActorSelectedAddress); set => Memory.Write1bBool(ActorSelectedAddress, value); }
        public static bool CameraFollowActor { get => Memory.Read1bBool(CameraFollowActorAddress); set => Memory.Write1bBool(CameraFollowActorAddress, value); }
        public static bool CommandActive { get => Memory.Read1bBool(CommandActiveAddress); set => Memory.Write1bBool(CommandActiveAddress, value); }
        public static bool DrawGotoArrow { get => Memory.Read1bBool(DrawGotoArrowAddress); set => Memory.Write1bBool(DrawGotoArrowAddress, value); }
        public static bool EditOn { get => Memory.Read1bBool(EditOnAddress); set => Memory.Write1bBool(EditOnAddress, value); }
        public static bool Recording { get => Memory.Read1bBool(RecordingAddress); set => Memory.Write1bBool(RecordingAddress, value); }
        public static bool VehicleSelected { get => Memory.Read1bBool(VehicleSelectedAddress); set => Memory.Write1bBool(VehicleSelectedAddress, value); }
        public static short Actor { get => Memory.ReadInt16(ActorAddress); set => Memory.WriteInt16(ActorAddress, value); }
        public static short Actor2 { get => Memory.ReadInt16(Actor2Address); set => Memory.WriteInt16(Actor2Address, value); }
        public static ushort CurrentActor { get => Memory.ReadUInt16(CurrentActorAddress); set => Memory.WriteUInt16(CurrentActorAddress, value); }
        public static ushort CurrentCommand { get => Memory.ReadUInt16(CurrentCommandAddress); set => Memory.WriteUInt16(CurrentCommandAddress, value); }
        public static ushort CurrentMovieCommand { get => Memory.ReadUInt16(CurrentMovieCommandAddress); set => Memory.WriteUInt16(CurrentMovieCommandAddress, value); }
        public static ushort CurrentVehicle { get => Memory.ReadUInt16(CurrentVehicleAddress); set => Memory.WriteUInt16(CurrentVehicleAddress, value); }
        public static ushort NumActors { get => Memory.ReadUInt16(NumActorsAddress); set => Memory.WriteUInt16(NumActorsAddress, value); }
        public static ushort NumMovieCommands { get => Memory.ReadUInt16(NumMovieCommandsAddress); set => Memory.WriteUInt16(NumMovieCommandsAddress, value); }
        public static ushort NumVehicles { get => Memory.ReadUInt16(NumVehiclesAddress); set => Memory.WriteUInt16(NumVehiclesAddress, value); }
        public static uint PedModelId { get => Memory.ReadUInt32(PedModelIdAddress); set => Memory.WriteUInt32(PedModelIdAddress, value); }
        public static short Vehicle { get => Memory.ReadInt16(VehicleAddress); set => Memory.WriteInt16(VehicleAddress, value); }
        public static short Vehicle2 { get => Memory.ReadInt16(Vehicle2Address); set => Memory.WriteInt16(Vehicle2Address, value); }
        public static uint VehicleModelId { get => Memory.ReadUInt32(VehicleModelIdAddress); set => Memory.WriteUInt32(VehicleModelIdAddress, value); }
        public static eWeaponType WeaponType { get => (eWeaponType)Memory.ReadUInt32(WeaponTypeAddress); set => Memory.WriteUInt32(WeaponTypeAddress, (uint)value); }

        public static CVector GetCamHeading(int i) => Memory.ReadVector(CamHeadingAddress + i * 0xC);
        public static CVector GetCurrentPosition(int i) => Memory.ReadVector(CurrentPositionAddress + i * 0xC);
        public static CVector GetGotoPosition(int i) => Memory.ReadVector(GotoPositionAddress + i * 0xC);
        public static CPed GetActorPtr(int i) { int p = Memory.ReadInt32(ActorsAddress + i * 4); return p != 0 ? new CPed((IntPtr)p) : null; }
        public static CVehicle GetVehiclePtr(int i) { int p = Memory.ReadInt32(VehiclesAddress + i * 4); return p != 0 ? new CVehicle((IntPtr)p) : null; }
        public static CMovie GetMovie(int i) => new CMovie(MovieAddress + i * CMovie._Size);

        // ---- Métodos (cdecl) ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _BoolFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        public static bool SelectWeapon() => Memory.CallFunction<_BoolFn>(0x6032E0)();
        public static bool SelectVehicle() => Memory.CallFunction<_BoolFn>(0x603520)();
        public static bool SelectActor2() => Memory.CallFunction<_BoolFn>(0x603700)();
        public static bool SelectActor() => Memory.CallFunction<_BoolFn>(0x603980)();
        public static void PlayBack() => Memory.CallFunction<_VoidFn>(0x603C10)();
        public static void ProcessCommand() => Memory.CallFunction<_VoidFn>(0x604500)();
        public static void Draw() => Memory.CallFunction<_VoidFn>(0x605DB0)();
        public static void Update() => Memory.CallFunction<_VoidFn>(0x606270)();
        public static void ReInitialise() => Memory.CallFunction<_VoidFn>(0x6062F0)();
        public static void InitPlayBack() => Memory.CallFunction<_VoidFn>(0x606470)();
        public static void Initialise() => Memory.CallFunction<_VoidFn>(0x6065B0)();
    }
}

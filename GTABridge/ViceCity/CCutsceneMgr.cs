using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCutsceneMgr wrapper (Vice City 1.0 EN). Todo estático (cdecl) + globales.
    /// Direcciones verificadas contra plugin-sdk (CCutsceneMgr.h/.cpp).
    /// </summary>
    public static class CCutsceneMgr
    {
        // --- Globales ---
        public const int CutsceneNameAddress = 0x7EFE08;       // char* (variable que contiene el puntero)
        public const int RunningAddress = 0xA10AB2;            // bool
        public const int CutsceneObjectsAddress = 0x938288;    // CCutsceneObject**
        public const int NumCutsceneObjsAddress = 0xA0FC74;    // int32

        /// <summary>Nombre del cutscene actual (char* → string).</summary>
        public static IntPtr CutsceneName => (IntPtr)Memory.ReadInt32(CutsceneNameAddress);

        /// <summary>¿Hay un cutscene en ejecución?</summary>
        public static bool Running
        {
            get => Memory.Read1bBool(RunningAddress);
            set => Memory.Write1bBool(RunningAddress, value);
        }

        /// <summary>Array de objetos del cutscene (CCutsceneObject**).</summary>
        public static IntPtr CutsceneObjects => (IntPtr)Memory.ReadInt32(CutsceneObjectsAddress);

        /// <summary>Número de objetos del cutscene actual.</summary>
        public static int NumCutsceneObjs
        {
            get => Memory.ReadInt32(NumCutsceneObjsAddress);
            set => Memory.WriteInt32(NumCutsceneObjsAddress, value);
        }

        /// <summary>Objeto de cutscene por índice.</summary>
        public static CCutsceneObject GetCutsceneObject(int i)
        {
            IntPtr arr = CutsceneObjects;
            if (arr == IntPtr.Zero) return null;
            int ptr = Memory.ReadInt32(arr.ToInt32() + i * 4);
            return ptr == 0 ? null : new CCutsceneObject(ptr);
        }

        // --- Funciones (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IntFn();

        /// <summary>CCutsceneMgr::GetCutsceneTimeInMilliseconds — 0x405F60.</summary>
        public static int GetCutsceneTimeInMilliseconds() => Memory.CallFunction<_IntFn>(0x405F60)();
    }
}

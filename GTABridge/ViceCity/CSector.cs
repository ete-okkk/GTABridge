using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CSector wrapper (Vice City 1.0 EN). Size: <b>0x28</b>.
    /// <para>
    /// A world sector stores 10 linked lists of pointers (<see cref="CPtrList"/>) with the
    /// entities that fall inside it and those that overlap it. Layout verified against plugin-sdk
    /// (CSector.h) and the binary (<c>CWorld::ms_aSectors</c>).
    /// </para>
    /// </summary>
    public class CSector
    {
        public const int _Size = 0x28;

        public int BaseAddress;

        public CSector(IntPtr baseAddress) { BaseAddress = baseAddress.ToInt32(); }
        public CSector(int baseAddress) { BaseAddress = baseAddress; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private CPtrList List(int offset) => new CPtrList(BaseAddress + offset);

        public CPtrList BuildingList => List(0x0);
        public CPtrList BuildingOverlapList => List(0x4);
        public CPtrList ObjectList => List(0x8);
        public CPtrList ObjectOverlapList => List(0xC);
        public CPtrList VehicleList => List(0x10);
        public CPtrList VehicleOverlapList => List(0x14);
        public CPtrList PedList => List(0x18);
        public CPtrList PedOverlapList => List(0x1C);
        public CPtrList DummyList => List(0x20);
        public CPtrList DummyOverlapList => List(0x24);
    }
}

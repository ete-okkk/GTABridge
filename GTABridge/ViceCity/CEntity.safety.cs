using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Pointer validation for <see cref="CEntity"/> (and every subclass).
    ///
    /// <para>
    /// Entity pointers come from the game (a ped list, a vehicle seed, a callback) and can be
    /// stale: the entity may have been removed from the world and its slot reused or freed.
    /// Reading one of those produces a native access violation, which .NET Framework 4 cannot
    /// catch, so the pointer is checked before anything is read from it.
    /// </para>
    /// </summary>
    public partial class CEntity
    {
        /// <summary>
        /// True when <paramref name="address"/> looks like a live entity: the address and the
        /// vtable pointer it starts with are readable and lie in user space.
        /// </summary>
        /// <param name="address">Address to check. 0 is never valid.</param>
        public static bool IsValidAddress(int address)
        {
            // An entity starts with the vtable pointer, so "readable" already implies a
            // plausible object; a freed slot usually leaves 0 or an unmapped page behind.
            // The check itself lives in Memory so it is unit-tested (touching this type
            // outside the game runs its native static initialisers).
            return Memory.IsValidObject(address);
        }

        /// <summary>Instance form of <see cref="IsValidAddress"/>; never touches this entity's memory.</summary>
        public bool IsValid
        {
            get { return IsValidAddress(BaseAddress); }
        }

        /// <summary>
        /// World position of the entity, or <c>default</c> when the entity pointer is not
        /// valid. Reading <see cref="CEntity.Placement"/> on a stale pointer is an access
        /// violation, so use this on anything you did not create yourself.
        /// </summary>
        public CVector PositionOrZero
        {
            get { return IsValid ? Placement.pos : default(CVector); }
        }

        /// <summary>
        /// Casts the entity to <typeparamref name="T"/> when it is valid, or returns null.
        /// The caller is responsible for knowing the concrete type (the SDK does not walk the
        /// vtable to guess it: <c>CEntity.Type</c> is a 3-bit field that cannot tell a ped from
        /// an object).
        /// </summary>
        public T As<T>() where T : CEntity
        {
            return IsValid ? (T)Activator.CreateInstance(typeof(T), (IntPtr)BaseAddress) : null;
        }
    }
}

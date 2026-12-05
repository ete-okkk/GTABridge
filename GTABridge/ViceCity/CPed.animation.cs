using System;

namespace GTABridge.ViceCity
{
    public partial class CPed
    {
        /// <summary>
        /// Blends an animation onto the ped's RenderWare clump (<c>CAnimManager::BlendAnimation</c>,
        /// 0x405640). <paramref name="assocGroupId"/> is a Sanny <c>AnimGroup</c> value and
        /// <paramref name="animationId"/> the global animation id (as Sanny lists it), which must
        /// fall inside that group's block; <paramref name="blend"/> is the blend/speed the engine
        /// uses.
        ///
        /// <para>
        /// Returns the association the game created, or null when the ped has no clump, the clump
        /// has no animation data (it is initialised first, as the engine does), or the animation
        /// id is not inside the group. Both checks matter: the native function dereferences the
        /// clump's <c>RpAnimBlendClumpData</c> and indexes the group without bounds checks, so a
        /// bad clump or id is an access violation, not an exception.
        /// </para>
        /// </summary>
        public CAnimBlendAssociation PlayAnimation(int assocGroupId, int animationId, float blend)
        {
            if (!IsValid)
                return null;
            if (!CAnimManager.HasAnimation(assocGroupId, animationId))
                return null;

            // CEntity::m_pRwObject at 0x4C (the clump for a ped, not an atomic). The generated
            // RwObject property reads the pointer; validating the first dword checks it is mapped.
            IntPtr clump = RwObject;
            if (clump == IntPtr.Zero || !Memory.IsReadable(clump.ToInt32(), 4))
                return null;

            // BlendAnimation reads *(clump + animOffset) without checking it. A clump created by
            // a model that was never initialised for animation has it null; RpAnimBlendClumpInit
            // creates it, which is exactly what CPed::SetModelIndex does.
            if (CAnimManager.GetClumpAnimationData(clump) == IntPtr.Zero)
            {
                CAnimManager.InitClumpAnimation(clump);
                if (CAnimManager.GetClumpAnimationData(clump) == IntPtr.Zero)
                    return null;
            }

            return CAnimManager.BlendAnimation(clump, assocGroupId, animationId, blend);
        }
    }
}

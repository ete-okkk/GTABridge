using System;

namespace GTASDK.ViceCity
{
    public partial class CPed
    {
        /// <summary>
        /// Blends an animation onto the ped's RenderWare clump (<c>CAnimManager::BlendAnimation</c>,
        /// 0x405640). <paramref name="assocGroupId"/> is a Sanny <c>AnimGroup</c> value and
        /// <paramref name="animationId"/> an index inside that group; <paramref name="blend"/>
        /// is the blend/speed the engine uses.
        ///
        /// <para>
        /// Returns the association the game created, or null when the ped has no clump or the
        /// animation does not exist. A native AV is not impossible here, so the clump pointer is
        /// validated first; the animation id is the caller's responsibility.
        /// </para>
        /// </summary>
        public CAnimBlendAssociation PlayAnimation(int assocGroupId, int animationId, float blend)
        {
            if (!IsValid)
                return null;
            if (assocGroupId < 0 || assocGroupId >= CAnimManager.NumAnimAssocDefinitions ||
                animationId < 0)
                return null;
            IntPtr clump = RwObject;
            if (clump == IntPtr.Zero || !Memory.IsReadable(clump.ToInt32(), 4))
                return null;
            return CAnimManager.BlendAnimation(clump, assocGroupId, animationId, blend);
        }
    }
}
